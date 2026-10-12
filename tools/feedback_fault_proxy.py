"""Loopback-only QA: lose the first successful feedback receipt per operation.

Requires the isolated QA API on 8790. No request headers/bodies are logged.
"""
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from urllib.request import Request, build_opener, ProxyHandler
from urllib.error import HTTPError
import threading

seen = set()
lock = threading.Lock()
opener = build_opener(ProxyHandler({}))

class Handler(BaseHTTPRequestHandler):
    def log_message(self, *args):
        pass

    def relay(self):
        if not self.path.startswith('/') or self.path.startswith('//'):
            self.send_error(400)
            return
        body = self.rfile.read(int(self.headers.get('Content-Length', '0')))
        headers = {k: v for k, v in self.headers.items()
                   if k.lower() in ('authorization', 'content-type', 'idempotency-key')}
        request = Request('http://127.0.0.1:8790' + self.path,
                          data=body if self.command != 'GET' else None,
                          headers=headers, method=self.command)
        try:
            try:
                response = opener.open(request, timeout=12)
            except HTTPError as error:
                response = error
            with response:
                code, payload = response.code, response.read()
            if self.command == 'POST' and self.path == '/v1/feedback' and code == 200:
                key = self.headers.get('Idempotency-Key')
                with lock:
                    if key not in seen:
                        seen.add(key)
                        code, payload = 503, b'{"code":"QA_RECEIPT_LOST"}'
        except OSError:
            code, payload = 502, b'{"code":"QA_UPSTREAM_UNAVAILABLE"}'
        self.send_response(code)
        self.send_header('Content-Type', 'application/json')
        self.send_header('Content-Length', str(len(payload)))
        self.end_headers()
        self.wfile.write(payload)

    do_GET = do_POST = do_PATCH = do_DELETE = relay

if __name__ == '__main__':
    with ThreadingHTTPServer(('127.0.0.1', 18797), Handler) as server:
        server.serve_forever()
