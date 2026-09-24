"""Loopback-only development API. No third-party dependencies or production login."""
import json
import secrets
import time
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from threading import Lock

class LocalServer(ThreadingHTTPServer):
    def __init__(self, address=('127.0.0.1', 8787)):
        super().__init__(address, Handler)
        self.sessions = {}
        self.lock = Lock()

class Handler(BaseHTTPRequestHandler):
    def log_message(self, *args):
        pass  # Do not log authorization headers or credentials.

    def reply(self, status, data):
        body = json.dumps(data, ensure_ascii=False).encode('utf-8')
        self.send_response(status)
        self.send_header('Content-Type', 'application/json; charset=utf-8')
        self.send_header('Content-Length', str(len(body)))
        self.send_header('Cache-Control', 'no-store')
        self.end_headers()
        self.wfile.write(body)

    def do_GET(self):
        if self.path == '/health':
            return self.reply(200, {'mode': 'local-test', 'protocol': 0})
        if self.path == '/policies':
            return self.reply(200, {'is_production_document': False, 'allow_publish': False, 'version': 'local-test-v1', 'terms': '本地测试用户协议：仅用于验证勾选、登录和选服流程；不创建正式账号，不发放奖励。', 'privacy': '本地测试隐私说明：不读取微信身份；测试凭证仅存于本机服务内存，重启即失效。'})
        if self.path == '/servers':
            token = self.headers.get('Authorization', '').removeprefix('Bearer ')
            with self.server.lock:
                expires = self.server.sessions.get(token, 0)
            if expires <= time.time():
                return self.reply(401, {'error': 'session_expired'})
            return self.reply(200, {'servers': [{'id': 'local-1', 'name': '本地联调服', 'status': 'api-only'}]})
        self.reply(404, {'error': 'not_found'})

    def do_POST(self):
        if self.path != '/dev/login':
            return self.reply(404, {'error': 'not_found'})
        try:
            length = int(self.headers.get('Content-Length', '0'))
            if not 0 < length <= 4096:
                return self.reply(400, {'error': 'invalid_body'})
            self.connection.settimeout(8)
            data = json.loads(self.rfile.read(length))
            if not isinstance(data, dict) or data.get('acknowledge_test_mode') is not True:
                return self.reply(400, {'error': 'test_ack_required'})
        except (ValueError, OSError):
            return self.reply(400, {'error': 'invalid_body'})
        if data.get('policy_version') != 'local-test-v1':
            return self.reply(409, {'error': 'policy_version_changed'})
        token = secrets.token_urlsafe(32)
        with self.server.lock:
            now = time.time()
            self.server.sessions = {k: v for k, v in self.server.sessions.items() if v > now}
            if len(self.server.sessions) >= 1000:
                return self.reply(429, {'error': 'session_limit'})
            self.server.sessions[token] = now + 3600
        self.reply(200, {'token': token, 'expires_in': 3600, 'mode': 'local-test'})

if __name__ == '__main__':
    print('Local test API: http://127.0.0.1:8787 (Ctrl+C to stop)', flush=True)
    with LocalServer() as server:
        server.serve_forever()
