"""Local-only UI05 player fault harness. Never use a real player database."""
import json
import socket
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / 'server' / 'local'))
from app import Handler, LocalServer


class FaultHandler(Handler):
    def disconnect(self):
        self.close_connection = True
        try:
            self.connection.shutdown(socket.SHUT_RDWR)
        except OSError:
            pass

    def reply(self, status, data):
        counts = self.server.fault_counts
        drop = False
        if self.path == '/training/open':
            counts['open_requests'] += 1
        if self.path == '/training/action' and status == 200:
            counts['actions'] += 1
            if counts['actions'] == 5 and not self.server.lobby_failure:
                counts['action_dropped'] += 1
                drop = True
        if self.path == '/training/save':
            counts['save_requests'] += 1
            if status == 200 and data.get('kind') == 'committed' and not counts['save_dropped'] and not self.server.lobby_failure:
                counts['save_dropped'] += 1
                drop = True
        if self.path == '/training/status':
            counts['status_requests'] += 1
            if (self.server.hold_status and not (self.server.evidence.parent / 'release-status').exists()) or (not self.server.hold_status and counts['status_requests'] <= 2):
                counts['status_dropped'] += 1
                drop = True
        if self.server.lobby_failure and self.path == '/v1/lobby' and counts['save_requests'] > 0:
            counts['lobby_requests'] += 1
            if counts['lobby_requests'] <= 2:
                counts['lobby_failed'] += 1
                status, data = 503, {'code': 'TEST_LOBBY_UNAVAILABLE'}
        self.server.evidence.write_text(json.dumps(counts, indent=2), encoding='utf-8')
        if drop:
            self.disconnect()
            return
        super().reply(status, data)


if __name__ == '__main__':
    if len(sys.argv) not in (2, 3) or (len(sys.argv) == 3 and sys.argv[2] not in ('--hold-status', '--lobby-after-save')):
        raise SystemExit('Usage: tutorial_network_fault_server.py <new .artifacts directory> [--hold-status|--lobby-after-save]')
    output = Path(sys.argv[1]).resolve()
    if not output.is_relative_to(ROOT / '.artifacts') or output.exists():
        raise SystemExit('Require a new directory inside this repository .artifacts')
    output.mkdir(parents=True)
    with LocalServer(('127.0.0.1', 8790), state_path=str(output / 'state.sqlite')) as server:
        server.RequestHandlerClass = FaultHandler
        server.evidence = output / 'fault-counts.json'
        server.lobby_failure = '--lobby-after-save' in sys.argv
        server.hold_status = '--hold-status' in sys.argv
        server.fault_counts = dict(open_requests=0, actions=0, action_dropped=0, save_requests=0, save_dropped=0, status_requests=0, status_dropped=0, lobby_requests=0, lobby_failed=0)
        server.serve_forever()
