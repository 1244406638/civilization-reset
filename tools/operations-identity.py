"""Create a new private operator config without printing or saving raw tokens."""
import argparse
import getpass
import hashlib
import json
import os
from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / 'server' / 'local'))
from operations import identities

parser = argparse.ArgumentParser()
parser.add_argument('--output', required=True, help='New private JSON file outside Git')
parser.add_argument('--operator', required=True)
parser.add_argument('--roles', nargs='+', required=True)
args = parser.parse_args()
target = Path(args.output).resolve()
repo = Path(__file__).resolve().parents[1]
if target.is_relative_to(repo):
    parser.error('Store real identity configuration outside the repository')
token = getpass.getpass('Operator token (32-512 characters, store in your password manager): ')
if not 32 <= len(token) <= 512 or token != getpass.getpass('Confirm token: '):
    parser.error('Invalid token or confirmation mismatch')
config = {'operators': [dict(operator_id=args.operator, token_sha256=hashlib.sha256(token.encode()).hexdigest(), roles=args.roles)]}
identities(config)
fd = os.open(target, os.O_WRONLY | os.O_CREAT | os.O_EXCL, 0o600)
with os.fdopen(fd, 'w', encoding='utf-8') as stream:
    json.dump(config, stream, ensure_ascii=False, indent=2)
print('Identity hash configuration created; no plaintext token was stored. On Windows, restrict its ACL to the service owner.')
