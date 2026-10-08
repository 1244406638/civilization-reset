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
    def __init__(self, node, script):
        self.lock = threading.Lock()
        self.responses = queue.Queue()
        self.process = subprocess.Popen([node, str(script)], stdin=subprocess.PIPE,
            stdout=subprocess.PIPE, stderr=subprocess.DEVNULL, text=True, encoding='utf-8',
            creationflags=getattr(subprocess, 'CREATE_NO_WINDOW', 0))
        threading.Thread(target=self._read, daemon=True).start()
        try:
            self.port = self.call('health')['port']
        except Exception:
            self.close()
            raise

    def _read(self):
        try:
            for line in self.process.stdout:
                if len(line)>1048576:break
                self.responses.put(json.loads(line))
        except (ValueError, OSError):
            pass
        self.responses.put(None)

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
        if self.process.poll() is None:
            self.process.terminate()
            try:self.process.wait(timeout=3)
            except subprocess.TimeoutExpired:self.process.kill();self.process.wait()
        for pipe in (self.process.stdin,self.process.stdout):
            if pipe:pipe.close()


def configured_bridge():
    node=os.environ.get('CR_ROOM_NODE')
    script=os.environ.get('CR_ROOM_SCRIPT')
    config=Path(__file__).with_name('room-config.json')
    if not node and config.is_file():
        value=json.loads(config.read_text(encoding='utf-8'))
        node=value['node'];script=value['script']
    if not node:return None
    return RoomBridge(node,Path(script or str(Path(__file__).resolve().parents[1]/'room'/'host.ts')))
