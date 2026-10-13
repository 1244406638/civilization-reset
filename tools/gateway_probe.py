"""Read-only TLS/API/WSS probe. Never obtains a login session or a room seat."""
import argparse
import base64
import hashlib
import http.client
import json
import os
import socket
import ssl

HOST = 'res.likebing.asia'


def connect(address):
    raw = socket.create_connection((address, 443), timeout=10)
    try:
        return ssl.create_default_context().wrap_socket(raw, server_hostname=HOST)
    except Exception:
        raw.close()
        raise


def probe(address=HOST):
    checks = {}
    for path, expected in [('/health.txt', 200), ('/v1/servers', 401),
                           ('/dev/login', 404), ('/internal/v1/content/drafts', 404)]:
        with connect(address) as stream:
            stream.sendall(f'GET {path} HTTP/1.1\r\nHost: {HOST}\r\nConnection: close\r\n\r\n'.encode())
            reply = http.client.HTTPResponse(stream)
            reply.begin()
            checks[path] = reply.status == expected
            reply.close()
    with connect(address) as stream:
        key = base64.b64encode(os.urandom(16)).decode()
        stream.sendall((f'GET /room HTTP/1.1\r\nHost: {HOST}\r\nUpgrade: websocket\r\n'
                        f'Connection: Upgrade\r\nSec-WebSocket-Version: 13\r\nSec-WebSocket-Key: {key}\r\n\r\n').encode())
        # Read headers without buffering bytes from the first WebSocket frame.
        header = bytearray()
        while not header.endswith(b'\r\n\r\n'):
            chunk = stream.recv(1)
            if not chunk or len(header) >= 16384:
                raise ValueError('Invalid upgrade headers')
            header.extend(chunk)
        lines = header.decode('ascii').split('\r\n')
        headers = {name.lower(): value for name, value in (line.split(':', 1) for line in lines[1:] if ':' in line)}
        expected = base64.b64encode(hashlib.sha1((key + '258EAFA5-E914-47DA-95CA-C5AB0DC85B11').encode()).digest()).decode()
        checks['wss_upgrade'] = (lines[0].startswith('HTTP/1.1 101 ')
                                 and headers.get('sec-websocket-accept', '').strip() == expected)
        if checks['wss_upgrade']:
            data = json.dumps({'type': 'authenticate', 'room_ticket': 'invalid-probe-ticket'}).encode()
            mask = os.urandom(4)
            stream.sendall(bytes([0x81, 0x80 | len(data)]) + mask + bytes(value ^ mask[i % 4] for i, value in enumerate(data)))
            def read_exact(size):
                value = bytearray()
                while len(value) < size:
                    part = stream.recv(size - len(value))
                    if not part:
                        raise ValueError('Truncated frame')
                    value.extend(part)
                return bytes(value)
            first, second = read_exact(2)
            size = second & 127
            if size > 125 or second & 128:
                raise ValueError('Invalid close frame')
            payload = read_exact(size)
            checks['invalid_grant_rejected'] = first == 0x88 and payload[:2] == (1008).to_bytes(2, 'big')
    return checks


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('--connect-address', default=HOST, choices=[HOST, '127.0.0.1'])
    args = parser.parse_args()
    try:
        checks = probe(args.connect_address)
        passed = bool(checks) and all(checks.values()) and checks.get('invalid_grant_rejected', False)
        print(json.dumps({'passed': passed, 'connection': args.connect_address, 'checks': checks}))
    except (OSError, ValueError, http.client.HTTPException) as error:
        passed = False
        print(json.dumps({'passed': False, 'connection': args.connect_address, 'error_type': type(error).__name__}))
    raise SystemExit(0 if passed else 1)
