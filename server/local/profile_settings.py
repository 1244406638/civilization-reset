"""FD24 account preferences; contract: tools/protocols/profile-settings-v1.md."""
import json
import math

MAX_REVISION = 2147483647
ENUMS = {'quality': ('low', 'standard', 'high'),
         'text_size': ('standard', 'large'),
         'control_layout': ('default', 'left_handed')}
FIELDS = {'music_volume', 'effects_volume', 'vibration', *ENUMS}


class VersionConflict(Exception):
    pass


def validate_fields(fields):
    if not isinstance(fields, dict) or set(fields) - FIELDS:
        raise ValueError('Invalid settings fields')
    for key, value in fields.items():
        if key in ('music_volume', 'effects_volume'):
            if type(value) not in (int, float) or not 0 <= value <= 1 or not math.isfinite(value):
                raise ValueError('Invalid volume')
        elif key == 'vibration':
            if type(value) is not bool:
                raise ValueError('Invalid vibration')
        elif not isinstance(value, str) or value not in ENUMS[key]:
            raise ValueError('Invalid setting enum')


class ProfileSettings:
    def __init__(self, db):
        self.db = db
        with db:
            db.execute('CREATE TABLE IF NOT EXISTS account_settings (account_id TEXT PRIMARY KEY, revision INTEGER NOT NULL, body TEXT NOT NULL)')

    def read(self, account):
        row = self.db.execute('SELECT revision,body FROM account_settings WHERE account_id=?', (account,)).fetchone()
        if row is None:
            return {'settings': {}, 'revision': 0}
        revision, body = row
        if type(revision) is not int or not 1 <= revision <= MAX_REVISION:
            raise RuntimeError('Invalid stored revision')
        try:
            settings = json.loads(body)
            validate_fields(settings)
        except (ValueError, TypeError) as exc:
            raise RuntimeError('Invalid stored settings') from exc
        return {'settings': settings, 'revision': revision}

    def patch(self, account, data):
        if not isinstance(data, dict) or set(data) != {'changed_fields', 'expected_revision'}:
            raise ValueError('Invalid patch')
        fields, revision = data['changed_fields'], data['expected_revision']
        validate_fields(fields)
        if not fields or type(revision) is not int or not 0 <= revision <= MAX_REVISION:
            raise ValueError('Invalid revision or empty patch')
        # The HTTP server serializes access to its shared connection; BEGIN IMMEDIATE
        # also serializes independent connections against the same SQLite database.
        with self.db:
            self.db.execute('BEGIN IMMEDIATE')
            current = self.read(account)
            if current['revision'] != revision:
                raise VersionConflict()
            merged = {**current['settings'], **fields}
            if merged == current['settings']:
                return current
            if revision == MAX_REVISION:
                raise RuntimeError('Revision exhausted')
            self.db.execute('INSERT INTO account_settings VALUES(?,?,?) ON CONFLICT(account_id) DO UPDATE SET revision=excluded.revision,body=excluded.body',
                            (account, revision + 1, json.dumps(merged, allow_nan=False)))
            return {'settings': merged, 'revision': revision + 1}
