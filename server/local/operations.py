"""Isolated operations draft workflow. No game-state or release side effects."""
import hashlib
import hmac
import json
import re
import sqlite3
import time
import uuid
from datetime import date
from operations_validation import validate
from cosmetics import check_offer_version

ROLES = {'editor', 'reviewer', 'publisher', 'support', 'operations', 'auditor'}
KINDS = {'map', 'boss', 'rule', 'task', 'codex', 'spirit', 'offer', 'era', 'announcement', 'proposal'}


class Fault(Exception):
    def __init__(self, status, code):
        self.status, self.code = status, code


def encoded(value):
    return json.dumps(value, ensure_ascii=False, sort_keys=True, separators=(',', ':'), allow_nan=False)


def digest(value):
    return hashlib.sha256(encoded(value).encode()).hexdigest()


def identifier(value):
    return isinstance(value, str) and re.fullmatch(r'[A-Za-z0-9_-]{1,64}', value)


def identities(config):
    if not isinstance(config, dict) or set(config) != {'operators'} or not isinstance(config['operators'], list) or not 1 <= len(config['operators']) <= 100:
        raise ValueError('INVALID_IDENTITY_CONFIG')
    seen_ids, seen_keys = set(), set()
    result = []
    for entry in config['operators']:
        if not isinstance(entry, dict) or set(entry) != {'operator_id', 'token_sha256', 'roles'}:
            raise ValueError('INVALID_IDENTITY_CONFIG')
        name, key, roles = entry['operator_id'], entry['token_sha256'], entry['roles']
        if not identifier(name) or not isinstance(key, str) or not re.fullmatch('[a-f0-9]{64}', key) or not isinstance(roles, list) or not roles or any(not isinstance(r, str) or r not in ROLES for r in roles):
            raise ValueError('INVALID_IDENTITY_CONFIG')
        if name in seen_ids or key in seen_keys:
            raise ValueError('DUPLICATE_IDENTITY')
        seen_ids.add(name)
        seen_keys.add(key)
        result.append(dict(entry))
    return result


class Operations:
    def __init__(self, db, operators, game_db=None):
        self.db = db
        self.game_db = game_db
        self.operators = identities(operators)
        db.executescript('''
            CREATE TABLE IF NOT EXISTS ops_drafts(
              id TEXT PRIMARY KEY, revision INTEGER NOT NULL, status TEXT NOT NULL, content TEXT NOT NULL);
            CREATE TABLE IF NOT EXISTS ops_audit(
              seq INTEGER PRIMARY KEY AUTOINCREMENT, body TEXT NOT NULL);
        ''')
        db.commit()

    def authenticate(self, token):
        if not isinstance(token, str) or not 32 <= len(token) <= 512:
            raise Fault(401, 'UNAUTHORIZED')
        key = hashlib.sha256(token.encode()).hexdigest()
        for entry in self.operators:
            if hmac.compare_digest(key, entry['token_sha256']):
                return {'operator_id': entry['operator_id'], 'roles': list(entry['roles'])}
        raise Fault(401, 'UNAUTHORIZED')

    @staticmethod
    def permit(actor, *roles):
        if not set(actor['roles']).intersection(roles):
            raise Fault(403, 'FORBIDDEN')

    def row(self, identity):
        row = self.db.execute('SELECT id,revision,status,content FROM ops_drafts WHERE id=?', (identity,)).fetchone()
        if not row:
            raise Fault(404, 'NOT_FOUND')
        return dict(id=row[0], revision=row[1], status=row[2], content=json.loads(row[3]))

    def read(self, actor, path, after=0):
        if path == '/internal/v1/me':
            return actor
        if path == '/internal/v1/audit':
            self.permit(actor, 'auditor')
            rows = self.db.execute('SELECT seq,body FROM ops_audit WHERE seq>? ORDER BY seq LIMIT 100', (after,)).fetchall()
            return {'entries': [dict(json.loads(body), sequence=seq) for seq, body in rows], 'next_cursor': rows[-1][0] if rows else after}
        if path == '/internal/v1/content/drafts':
            self.permit(actor, 'editor', 'reviewer', 'publisher', 'operations')
            return {'entries': [self.row(r[0]) for r in self.db.execute('SELECT id FROM ops_drafts ORDER BY rowid DESC LIMIT 100')]}
        profile = re.fullmatch(r'/internal/v1/(accounts|players)/([A-Za-z0-9_-]{1,128})/(profiles|profile)', path)
        if profile and (profile[1],profile[3]) in (('accounts','profiles'),('players','profile')):
            return self.profile_lookup(actor, profile[1], profile[2])
        match = re.fullmatch(r'/internal/v1/matches/([A-Za-z0-9_-]{1,128})', path)
        ledger = re.fullmatch(r'/internal/v1/players/([A-Za-z0-9_-]{1,128})/ledgers', path)
        feedback = re.fullmatch(r'/internal/v1/feedback/([a-f0-9]{32})', path)
        contribution = re.fullmatch(r'/internal/v1/(players|worlds)/([A-Za-z0-9_-]{1,128})/contributions', path)
        if match or ledger or feedback or contribution:
            self.permit(actor, 'support')
            if self.game_db is None:
                raise Fault(503, 'GAME_DATABASE_UNAVAILABLE')
            if contribution:
                result = self.contributions(contribution[1], contribution[2])
            elif match:
                row = self.game_db.execute('SELECT world,started,week,rule,state FROM fw_starts WHERE match=?', (match[1],)).fetchone()
                if not row:
                    raise Fault(404, 'NOT_FOUND')
                result = dict(match_id=match[1], world_id=row[0], started_at=row[1], week_key=row[2], score_rule_version=row[3], state=row[4], scope='formal')
            elif ledger:
                if not self.game_db.execute('SELECT 1 FROM fw_profiles WHERE player=?', (ledger[1],)).fetchone():
                    raise Fault(404, 'NOT_FOUND')
                rows = self.game_db.execute('SELECT match,delta FROM fw_wallet_entries WHERE player=? ORDER BY rowid DESC LIMIT 100', (ledger[1],)).fetchall()
                result = dict(player_id=ledger[1], wallet_entries=[dict(match_id=m, delta=d) for m, d in rows], scope='formal', limit=100)
            else:
                row = self.game_db.execute('SELECT body FROM feedback WHERE feedback_id=?', (feedback[1],)).fetchone()
                if not row:
                    raise Fault(404, 'NOT_FOUND')
                body = json.loads(row[0])
                result = dict(feedback_id=feedback[1], **{k: body.get(k) for k in ('category', 'text', 'match_id', 'error_id', 'client_build')})
            # Audit access without copying personal content to the audit record.
            audit = dict(operation_id=uuid.uuid4().hex, operator_id=actor['operator_id'], permission='support', target_type=contribution[1] + '_contributions' if contribution else 'query', target_id=contribution[2] if contribution else (match or ledger or feedback)[1], before_hash=digest(None), after_hash=digest(result), reason='support_read', created_at=time.time(), request_id=uuid.uuid4().hex)
            with self.db:
                self.db.execute('INSERT INTO ops_audit(body) VALUES(?)', (encoded(audit),))
            return result
        raise Fault(404, 'NOT_FOUND')

    def profile_lookup(self, actor, kind, identity):
        self.permit(actor, 'support')
        if self.game_db is None:
            raise Fault(503, 'GAME_DATABASE_UNAVAILABLE')
        column = 'account' if kind == 'accounts' else 'player'
        rows = self.game_db.execute('SELECT world,player,revision,body FROM fw_profiles WHERE '+column+'=? ORDER BY world,player LIMIT 101', (identity,)).fetchall()
        if not rows:
            raise Fault(404, 'NOT_FOUND')
        try:
            entries = [dict(world_id=w,player_id=p,revision=r,display_name=json.loads(b).get('display_name')) for w,p,r,b in rows[:100]]
            if any(not isinstance(e['display_name'],str) for e in entries):
                raise ValueError()
        except (ValueError,AttributeError,TypeError):
            raise Fault(503, 'INVALID_PROFILE_STORAGE')
        result = dict(scope='formal',entries=entries,limit=100,truncated=len(rows)>100)
        audit = dict(operation_id=uuid.uuid4().hex,operator_id=actor['operator_id'],permission='support',
                     target_type=kind+'_profiles',target_id=digest(identity) if kind=='accounts' else identity,
                     before_hash=digest(None),after_hash=digest(result),reason='profile_lookup',created_at=time.time(),request_id=uuid.uuid4().hex)
        with self.db:
            self.db.execute('INSERT INTO ops_audit(body) VALUES(?)',(encoded(audit),))
        return result

    def contributions(self, kind, identity):
        # One read snapshot keeps the total, allocations and refunds consistent.
        with self.game_db:
            self.game_db.execute('BEGIN')
            if kind == 'players':
                if not self.game_db.execute('SELECT 1 FROM fw_profiles WHERE player=?', (identity,)).fetchone():
                    raise Fault(404, 'NOT_FOUND')
                rows = self.game_db.execute('''SELECT e.match,e.day,e.eligible,
                    EXISTS(SELECT 1 FROM fw_refunds f WHERE f.match=e.match AND f.account=e.account),
                    s.state,r.body FROM fw_eligibility e JOIN fw_starts s ON s.match=e.match
                    LEFT JOIN fw_results r ON r.match=e.match AND r.player=e.player
                    WHERE e.player=? ORDER BY e.rowid DESC LIMIT 100''', (identity,)).fetchall()
                entries = [dict(match_id=m,day_key=d,eligible=bool(e),refunded=bool(f),match_state=s,
                                points=json.loads(b)['world_contribution'] if b is not None else None)
                           for m,d,e,f,s,b in rows]
                return dict(player_id=identity,entries=entries,scope='formal',limit=100)
            exists = self.game_db.execute('''SELECT 1 FROM fw_profiles WHERE world=?
                UNION ALL SELECT 1 FROM fw_starts WHERE world=?
                UNION ALL SELECT 1 FROM fw_era_config WHERE world=? LIMIT 1''', (identity,identity,identity)).fetchone()
            if not exists:
                raise Fault(404, 'NOT_FOUND')
            total = self.game_db.execute('SELECT coalesce(sum(points),0) FROM fw_contributions WHERE world=?', (identity,)).fetchone()[0]
            rows = self.game_db.execute('''SELECT c.match,c.points,s.started,s.state
                FROM fw_contributions c JOIN fw_starts s ON s.match=c.match
                WHERE c.world=? ORDER BY c.rowid DESC LIMIT 100''', (identity,)).fetchall()
            return dict(world_id=identity,total_points=total,scope='formal',limit=100,
                        entries=[dict(match_id=m,points=p,started_at_ms=t,match_state=s) for m,p,t,s in rows])

    def wish_summary(self, actor, from_day, to_day):
        self.permit(actor, 'editor', 'reviewer', 'operations')
        if any(not isinstance(d, str) or not re.fullmatch(r'\d{4}-\d{2}-\d{2}', d) for d in (from_day,to_day)):
            raise Fault(400, 'INVALID_DATE_RANGE')
        try:
            span = (date.fromisoformat(to_day)-date.fromisoformat(from_day)).days
        except ValueError:
            raise Fault(400, 'INVALID_DATE_RANGE')
        if not 0 <= span <= 30:
            raise Fault(400, 'INVALID_DATE_RANGE')
        if self.game_db is None:
            raise Fault(503, 'GAME_DATABASE_UNAVAILABLE')
        # SQL returns only anonymous aggregates, never raw wish text or identity.
        rows = self.game_db.execute('''SELECT day,json_extract(body,'$.category'),status,count(*)
            FROM wishes WHERE day>=? AND day<=?
            GROUP BY day,json_extract(body,'$.category'),status
            ORDER BY day,json_extract(body,'$.category'),status''', (from_day,to_day)).fetchall()
        categories = {'exhibit','story','item','npc','experience'}
        statuses = {'received','aggregated','proposed','approved','rejected','released'}
        if any(c not in categories or s not in statuses for d,c,s,n in rows):
            raise Fault(503, 'INVALID_WISH_STORAGE')
        result = dict(from_day=from_day,to_day=to_day,timezone='Asia/Shanghai',
                      total=sum(n for d,c,s,n in rows),
                      entries=[dict(day=d,category=c,status=s,count=n) for d,c,s,n in rows])
        audit = dict(operation_id=uuid.uuid4().hex,operator_id=actor['operator_id'],permission='wish_summary',
                     target_type='wish_summary',target_id=from_day+'/'+to_day,before_hash=digest(None),after_hash=digest(result),
                     reason='aggregate_read',created_at=time.time(),request_id=uuid.uuid4().hex)
        with self.db:
            self.db.execute('INSERT INTO ops_audit(body) VALUES(?)',(encoded(audit),))
        return result

    def mutate(self, actor, method, path, data, request_id):
        if not identifier(request_id) or not isinstance(data, dict):
            raise Fault(400, 'INVALID_ARGUMENT')
        if data.get('operator_id', actor['operator_id']) != actor['operator_id']:
            raise Fault(403, 'OPERATOR_MISMATCH')
        revision, reason = data.get('expected_revision'), data.get('reason')
        if type(revision) is not int or revision < 0 or not isinstance(reason, str) or not 1 <= len(reason.strip()) <= 200:
            raise Fault(400, 'INVALID_ARGUMENT')
        preflight = re.fullmatch(r'/internal/v1/content/drafts/([a-f0-9]{32})/validate',path) if method == 'POST' else None
        if preflight:
            self.permit(actor,'editor','reviewer','publisher','operations')
            if set(data)-{'expected_revision','reason','operator_id','world_id'}:
                raise Fault(400,'INVALID_ARGUMENT')
            with self.db:
                self.db.execute('BEGIN IMMEDIATE')
                row=self.row(preflight[1])
                if row['revision'] != revision:
                    raise Fault(409,'REVISION_CONFLICT')
                result=dict(validate(row['content']),draft_id=row['id'],revision=revision)
                world=data.get('world_id')
                if 'world_id' in data and (row['content']['kind']!='offer' or not isinstance(world,str) or not re.fullmatch(r'[A-Za-z0-9_-]{1,128}',world)):
                    raise Fault(400,'INVALID_ARGUMENT')
                if row['content']['kind']=='offer':
                    result.update(world_id=world,version_history_checked=False)
                    if world and self.game_db is not None and result['structural_valid']:
                        if self.game_db.execute("SELECT 1 FROM sqlite_master WHERE type='table' AND name='cosmetic_catalog_versions'").fetchone():
                            try:
                                check_offer_version(self.game_db,world,row['content']['payload'])
                            except ValueError:
                                result['errors'].append('OFFER_VERSION_CONFLICT')
                                result['release_blockers'].remove('OFFER_VERSION_HISTORY_NOT_VERIFIED')
                                result['release_blockers'].append('OFFER_VERSION_CONFLICT')
                            else:
                                result['release_blockers'].remove('OFFER_VERSION_HISTORY_NOT_VERIFIED')
                            result['version_history_checked']=True
                audit=dict(operation_id=uuid.uuid4().hex,operator_id=actor['operator_id'],permission='content_validate',target_type='content_draft',target_id=row['id'],before_hash=digest(row),after_hash=digest(result),reason=reason.strip(),created_at=time.time(),request_id=request_id)
                self.db.execute('INSERT INTO ops_audit(body) VALUES(?)',(encoded(audit),))
            return result
        # Restricted endpoints remain closed until real authoritative adapters exist.
        if path == '/internal/v1/content/releases' or re.fullmatch(r'/internal/v1/content/releases/[A-Za-z0-9_-]+/rollback', path):
            self.permit(actor, 'publisher')
            raise Fault(501, 'RELEASE_ADAPTER_UNAVAILABLE')
        if path == '/internal/v1/compensations':
            self.permit(actor, 'operations')
            raise Fault(501, 'COMPENSATION_ADAPTER_UNAVAILABLE')
        create = method == 'POST' and path == '/internal/v1/content/drafts'
        edit = re.fullmatch(r'/internal/v1/content/drafts/([a-f0-9]{32})', path) if method == 'PUT' else None
        submit = re.fullmatch(r'/internal/v1/content/drafts/([a-f0-9]{32})/submit', path) if method == 'POST' else None
        review = re.fullmatch(r'/internal/v1/proposals/([a-f0-9]{32})/review', path) if method == 'POST' else None
        if not any((create, edit, submit, review)):
            raise Fault(404, 'NOT_FOUND')
        permission = 'reviewer' if review else 'editor'
        self.permit(actor, permission)
        allowed = {'expected_revision', 'reason', 'operator_id'} | ({'content'} if create or edit else {'decision'} if review else set())
        if set(data) - allowed:
            raise Fault(400, 'INVALID_ARGUMENT')
        if create or edit:
            content = data.get('content')
            if not isinstance(content, dict) or set(content) != {'kind', 'title', 'payload'} or not isinstance(content['kind'], str) or content['kind'] not in KINDS or not isinstance(content['title'], str) or not 1 <= len(content['title'].strip()) <= 80 or not isinstance(content['payload'], dict):
                raise Fault(400, 'INVALID_CONTENT')
            if len(encoded(content).encode()) > 60000:
                raise Fault(413, 'CONTENT_TOO_LARGE')
        with self.db:
            self.db.execute('BEGIN IMMEDIATE')
            identity = uuid.uuid4().hex if create else (edit or submit or review)[1]
            before = None if create else self.row(identity)
            if revision != (0 if create else before['revision']):
                raise Fault(409, 'REVISION_CONFLICT')
            if edit and before['status'] not in ('draft', 'approved') or submit and before['status'] != 'draft' or review and before['status'] != 'in_review':
                raise Fault(409, 'INVALID_STATE')
            if review and data.get('decision') not in ('approved', 'rejected'):
                raise Fault(400, 'INVALID_DECISION')
            status = 'draft' if create or edit or review and data['decision'] == 'rejected' else 'in_review' if submit else 'approved'
            after = dict(id=identity, revision=revision + 1, status=status, content=data['content'] if create or edit else before['content'])
            self.db.execute('INSERT INTO ops_drafts VALUES(?,?,?,?) ON CONFLICT(id) DO UPDATE SET revision=excluded.revision,status=excluded.status,content=excluded.content', (identity, after['revision'], status, encoded(after['content'])))
            audit = dict(operation_id=uuid.uuid4().hex, operator_id=actor['operator_id'], permission=permission, target_type='content_draft', target_id=identity, before_hash=digest(before), after_hash=digest(after), reason=reason.strip(), created_at=time.time(), request_id=request_id)
            self.db.execute('INSERT INTO ops_audit(body) VALUES(?)', (encoded(audit),))
        return after
