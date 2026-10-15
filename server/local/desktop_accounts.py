"""Persistent invite-only desktop accounts. Transport/session adapter is separate."""
import hashlib
import hmac
import re
import secrets
import sqlite3
import time
from contextlib import contextmanager


class AccountError(ValueError):
    pass


def password_hash(password, salt):
    return hashlib.scrypt(password.encode('utf-8'), salt=salt, n=16384, r=8, p=1, dklen=32)


class DesktopAccounts:
    def __init__(self, path, clock=time.time, open_registration=False):
        self.path, self.clock = str(path), clock
        self.open_registration = open_registration
        with self.connect() as db:
            db.executescript('''
                CREATE TABLE IF NOT EXISTS desktop_accounts(
                    username TEXT PRIMARY KEY, account_id TEXT UNIQUE NOT NULL,
                    salt BLOB NOT NULL, digest BLOB NOT NULL);
                CREATE TABLE IF NOT EXISTS desktop_invites(
                    digest TEXT PRIMARY KEY, expires REAL NOT NULL, used INTEGER NOT NULL DEFAULT 0);
                CREATE TABLE IF NOT EXISTS desktop_attempts(
                    bucket TEXT PRIMARY KEY, failures INTEGER NOT NULL, until_time REAL NOT NULL);
            ''')

    @contextmanager
    def connect(self):
        db = sqlite3.connect(self.path, timeout=10)
        try:
            with db:
                yield db
        finally:
            db.close()

    @staticmethod
    def credentials(username, password):
        if not isinstance(username, str) or not re.fullmatch(r'[A-Za-z0-9_]{3,32}', username):
            raise AccountError('INVALID_ARGUMENT')
        if not isinstance(password, str) or not 10 <= len(password) <= 128:
            raise AccountError('INVALID_ARGUMENT')
        return username.lower()

    def invite(self, lifetime=86400):
        if not 60 <= lifetime <= 604800:
            raise ValueError('Invalid invite lifetime')
        code = secrets.token_urlsafe(24)
        with self.connect() as db:
            db.execute('INSERT INTO desktop_invites(digest,expires) VALUES(?,?)',
                       (hashlib.sha256(code.encode()).hexdigest(), self.clock() + lifetime))
        return code

    def register(self, username, password, invite=None, source=None):
        username = self.credentials(username, password)
        if not self.open_registration and (not isinstance(invite, str) or not 16 <= len(invite) <= 128):
            raise AccountError('INVITE_INVALID')
        account = 'desktop-' + secrets.token_hex(16)
        with self.connect() as db:
            db.execute('BEGIN IMMEDIATE')
            if self.open_registration:
                if not isinstance(source,str) or not 1<=len(source)<=128:raise AccountError('INVALID_ARGUMENT')
                bucket=hashlib.sha256(('register:'+source).encode()).hexdigest();now=self.clock()
                row=db.execute('SELECT failures,until_time FROM desktop_attempts WHERE bucket=?',(bucket,)).fetchone()
                if row and row[0]>=5 and row[1]>now:raise AccountError('RATE_LIMITED')
                db.execute('INSERT OR REPLACE INTO desktop_attempts VALUES(?,?,?)',(bucket,row[0]+1 if row and row[1]>now else 1,row[1] if row and row[1]>now else now+900))
            else:
                changed = db.execute('UPDATE desktop_invites SET used=1 WHERE digest=? AND used=0 AND expires>?',
                                     (hashlib.sha256(invite.encode()).hexdigest(), self.clock())).rowcount
                if changed != 1:raise AccountError('INVITE_INVALID')
            salt = secrets.token_bytes(16)
            digest = password_hash(password, salt)
            try:
                db.execute('INSERT INTO desktop_accounts VALUES(?,?,?,?)', (username, account, salt, digest))
            except sqlite3.IntegrityError:
                raise AccountError('ACCOUNT_EXISTS') from None
        return account

    def login(self, username, password, source):
        username = self.credentials(username, password)
        if not isinstance(source, str) or not 1 <= len(source) <= 128:
            raise AccountError('INVALID_ARGUMENT')
        buckets = [hashlib.sha256(v.encode()).hexdigest() for v in ('account:' + username, 'source:' + source)]
        success = None
        with self.connect() as db:
            db.execute('BEGIN IMMEDIATE')
            now = self.clock()
            for bucket in buckets:
                row = db.execute('SELECT failures,until_time FROM desktop_attempts WHERE bucket=?', (bucket,)).fetchone()
                if row and row[0] >= 5 and row[1] > now:
                    raise AccountError('RATE_LIMITED')
            row = db.execute('SELECT account_id,salt,digest FROM desktop_accounts WHERE username=?', (username,)).fetchone()
            derived = password_hash(password, row[1] if row else bytes(16))
            if row and hmac.compare_digest(derived, row[2]):
                success = row[0]
                db.execute('DELETE FROM desktop_attempts WHERE bucket=?', (buckets[0],))
            else:
                for bucket in buckets:
                    db.execute('''INSERT INTO desktop_attempts VALUES(?,1,?) ON CONFLICT(bucket) DO UPDATE SET
                        failures=CASE WHEN until_time<=? THEN 1 ELSE failures+1 END,
                        until_time=CASE WHEN until_time<=? THEN excluded.until_time ELSE until_time END''',
                               (bucket, now + 900, now, now))
        if success is None:
            raise AccountError('INVALID_CREDENTIALS')
        return success
