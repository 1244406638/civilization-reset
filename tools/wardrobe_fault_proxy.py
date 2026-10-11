"""Loopback-only HTTP fault fixture; never logs credentials or payloads.

Run with an isolated QA API on 8791 and a desktop QA client on 8790.
Mode file: healthy, drop_purchase, fail_refresh, reads_fail.
No WebSocket support: use only for wardrobe HTTP acceptance.
"""
import argparse
import http.client
import socket
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path


def run(mode_file, port=8790, upstream=8791):
    class Handler(BaseHTTPRequestHandler):
        def log_message(self, *args):
            pass

        def handle_request(self):
            mode = mode_file.read_text(encoding='utf-8').strip()
            if mode == 'reads_fail' and self.command == 'GET' and self.path.split('?')[0] in ('/v1/profile/appearance', '/v1/shop/offers'):
                self.send_response(503)
                self.send_header('Content-Length', '2')
                self.end_headers()
                self.wfile.write(b'{}')
                return
            body = self.rfile.read(int(self.headers.get('Content-Length', '0')))
            headers = {k: v for k, v in self.headers.items() if k.lower() not in ('host', 'connection', 'transfer-encoding')}
            conn = http.client.HTTPConnection('127.0.0.1', upstream, timeout=12)
            try:
                conn.request(self.command, self.path, body, headers)
                response = conn.getresponse()
                data = response.read()
                mutation = self.command in ('POST', 'PUT') and self.path in ('/v1/shop/purchases', '/v1/profile/appearance')
                if mutation and mode in ('drop_purchase', 'fail_refresh'):
                    mode_file.write_text('reads_fail', encoding='utf-8')
                    if mode == 'drop_purchase':
                        self.close_connection = True
                        self.connection.shutdown(socket.SHUT_RDWR)
                        return
                self.send_response(response.status)
                self.send_header('Content-Type', 'application/json')
                self.send_header('Content-Length', str(len(data)))
                self.end_headers()
                self.wfile.write(data)
            finally:
                conn.close()

        do_GET = do_POST = do_PUT = do_DELETE = do_PATCH = handle_request

    with ThreadingHTTPServer(('127.0.0.1', port), Handler) as server:
        server.serve_forever()


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('--mode-file', type=Path, required=True)
    args = parser.parse_args()
    run(args.mode_file)
