"""Private, serialized child-process RPC. Never log request bodies or room grants."""
import json
import os
from pathlib import Path
import queue
import subprocess
import threading
import uuid


class RoomError(Exception):
    pass


class RoomBridge:
    def __init__(self, node, script, result_handler=None):
        self.result_handler = result_handler
        self.events = queue.Queue(maxsize=64)
        self.delivery_lock = threading.RLock()
        self.reader_done = threading.Event()
        self.pending_event = None
        self.exit_recovered = False
        self.closed = threading.Event()
        self.lock = threading.Lock()
        self.responses = queue.Queue()
        self.process = subprocess.Popen([node, str(script)], stdin=subprocess.PIPE,
            stdout=subprocess.PIPE, stderr=subprocess.DEVNULL, text=True, encoding='utf-8',
            creationflags=getattr(subprocess, 'CREATE_NO_WINDOW', 0))
        threading.Thread(target=self._read, daemon=True).start()
        self.worker = threading.Thread(target=self._deliver, daemon=True)
        self.worker.start()
        try:
            health = self.call('health');self.port = health['port'];self.instance_id = health.get('instance_id', uuid.uuid4().hex)
        except Exception:
            self.close()
            raise

    def _read(self):
        try:
            for line in self.process.stdout:
                if len(line)>1048576:break
                reply = json.loads(line)
                if reply.get('event') in ('results.frozen','match.started'):
                    try:self.events.put_nowait(reply)
                    except queue.Full:pass  # Sender retries until durable acknowledgement.
                else:self.responses.put(reply)
        except (ValueError, OSError):
            pass
        self.responses.put(None)
        self.reader_done.set()

    def _dispatch(self):
        if self.pending_event is None:
            try:self.pending_event=self.events.get_nowait()
            except queue.Empty:return False
        event=self.pending_event
        if self.result_handler:self.result_handler(event)
        self.pending_event=None
        if not self.closed.is_set() and self.process.poll() is None:
            try:self.call('start_saved' if event['event']=='match.started' else 'results_saved',match=event['match_id'])
            except RoomError:pass
        return True

    def _deliver(self):
        while not self.closed.wait(.05):
            try:
                with self.delivery_lock:
                    while self._dispatch():pass
            except Exception:pass  # Retain the event for retry; never discard an uncommitted result.

    def recover_exited(self,recover):
        if self.exit_recovered or self.process.poll() is None or not self.reader_done.is_set():return
        with self.delivery_lock:
            while self._dispatch():pass
            recover()
            self.exit_recovered=True

    def call(self, op, **fields):
        with self.lock:
            if self.process.poll() is not None:raise RoomError('MATCH_SERVICE_UNAVAILABLE')
            identity=uuid.uuid4().hex
            try:
                self.process.stdin.write(json.dumps(dict(fields,op=op,id=identity))+'\n')
                self.process.stdin.flush()
                reply=self.responses.get(timeout=5)
                if not reply or reply.get('id')!=identity:raise OSError('RPC lost')
            except (OSError,queue.Empty):
                self.close()
                raise RoomError('MATCH_SERVICE_UNAVAILABLE') from None
            if reply.get('error'):raise RoomError(reply['error'])
            return reply['data']

    def close(self):
        self.closed.set()
        if self.process.poll() is None:
            self.process.terminate()
            try:self.process.wait(timeout=3)
            except subprocess.TimeoutExpired:self.process.kill();self.process.wait()
        if threading.current_thread() is not self.worker:self.worker.join(timeout=6)
        for pipe in (self.process.stdin,self.process.stdout):
            if pipe:pipe.close()


def configured_bridge(result_handler=None):
    node=os.environ.get('CR_ROOM_NODE')
    script=os.environ.get('CR_ROOM_SCRIPT')
    config=Path(__file__).with_name('room-config.json')
    if not node and config.is_file():
        value=json.loads(config.read_text(encoding='utf-8'))
        node=value['node'];script=value['script']
    if not node:return None
    return RoomBridge(node,Path(script or str(Path(__file__).resolve().parents[1]/'room'/'host.ts')),result_handler)
