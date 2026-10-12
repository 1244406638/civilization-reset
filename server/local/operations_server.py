"""Loopback-only admin service. Run with a separate database and identity file."""
import argparse
import json
import sqlite3
from http.server import BaseHTTPRequestHandler, HTTPServer
from pathlib import Path
from urllib.parse import parse_qs, urlsplit
from operations import Fault, Operations, encoded


class Handler(BaseHTTPRequestHandler):
    def log_message(self, *_):
        pass  # Never log credentials, URLs, or payloads.

    def respond(self, status, value, html=False):
        raw = value if html else encoded(value).encode()
        self.send_response(status)
        self.send_header('Content-Type', 'text/html; charset=utf-8' if html else 'application/json; charset=utf-8')
        self.send_header('Content-Length', str(len(raw)))
        self.send_header('Cache-Control', 'no-store')
        self.send_header('X-Content-Type-Options', 'nosniff')
        self.send_header('Content-Security-Policy', "default-src 'none'; script-src 'unsafe-inline'; style-src 'unsafe-inline'; connect-src 'self'; frame-ancestors 'none'")
        self.end_headers()
        self.wfile.write(raw)

    def dispatch(self):
        try:
            # DNS rebinding and cross-origin mutation protection on local HTTP.
            host = self.headers.get('Host', '')
            if host not in (f'127.0.0.1:{self.server.server_port}', f'localhost:{self.server.server_port}'):
                raise Fault(403, 'INVALID_HOST')
            origin = self.headers.get('Origin')
            if origin is not None and origin != 'http://' + host:
                raise Fault(403, 'INVALID_ORIGIN')
            parsed = urlsplit(self.path)
            if self.command == 'GET' and self.path == '/':
                return self.respond(200, Path(__file__).with_name('operations.html').read_bytes(), True)
            auth = self.headers.get('Authorization', '')
            if not auth.startswith('Bearer '):
                raise Fault(401, 'UNAUTHORIZED')
            actor = self.server.operations.authenticate(auth[7:])
            if self.command == 'GET':
                if parsed.path == '/internal/v1/wishes/summary':
                    query = parse_qs(parsed.query, keep_blank_values=True)
                    if set(query) != {'from','to'} or any(len(v) != 1 for v in query.values()):
                        raise Fault(400, 'INVALID_ARGUMENT')
                    result = self.server.operations.wish_summary(actor, query['from'][0], query['to'][0])
                    return self.respond(200, {'data': result})
                after = 0
                if parsed.query:
                    query = parse_qs(parsed.query, keep_blank_values=True)
                    if parsed.path != '/internal/v1/audit' or set(query) != {'after'} or len(query['after']) != 1 or not query['after'][0].isdigit() or len(query['after'][0]) > 12:
                        raise Fault(400, 'INVALID_ARGUMENT')
                    after = int(query['after'][0])
                result = self.server.operations.read(actor, parsed.path, after)
            else:
                if parsed.query or self.headers.get('Transfer-Encoding') or self.headers.get('Content-Type') != 'application/json':
                    raise Fault(400, 'INVALID_ARGUMENT')
                size = int(self.headers.get('Content-Length', '0'))
                if not 0 < size <= 65536:
                    raise Fault(413, 'INVALID_BODY_SIZE')
                data = json.loads(self.rfile.read(size), parse_constant=lambda _: (_ for _ in ()).throw(ValueError()))
                result = self.server.operations.mutate(actor, self.command, parsed.path, data, self.headers.get('X-Request-ID'))
            self.respond(200, {'data': result})
        except Fault as error:
            self.respond(error.status, {'code': error.code})
        except (ValueError, TypeError, UnicodeError, RecursionError):
            self.respond(400, {'code': 'INVALID_ARGUMENT'})
        except sqlite3.Error:
            self.respond(503, {'code': 'STORAGE_UNAVAILABLE'})

    do_GET = dispatch
    do_POST = dispatch
    do_PUT = dispatch

    def setup(self):
        super().setup()
        self.connection.settimeout(5)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--identities', required=True)
    parser.add_argument('--database', required=True)
    parser.add_argument('--port', type=int, default=8795)
    parser.add_argument('--game-database', help='Existing game database, opened read-only')
    args = parser.parse_args()
    config = json.loads(Path(args.identities).read_text(encoding='utf-8'))
    db = sqlite3.connect(args.database)
    server = HTTPServer(('127.0.0.1', args.port), Handler)
    game_db = sqlite3.connect(Path(args.game_database).resolve().as_uri() + '?mode=ro', uri=True) if args.game_database else None
    if game_db:
        game_db.execute('PRAGMA query_only=ON')
    server.operations = Operations(db, config, game_db)
    try:
        server.serve_forever()
    finally:
        server.server_close()
        db.close()
        if game_db:
            game_db.close()


if __name__ == '__main__':
    main()
