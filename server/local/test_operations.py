import hashlib
import json
import sqlite3
import threading
import unittest
import urllib.error
import urllib.request
from http.server import HTTPServer
from operations import Fault, Operations, identities
from operations_server import Handler


def config():
    return {'operators': [dict(operator_id=r, token_sha256=hashlib.sha256((r * 40).encode()).hexdigest(), roles=[r]) for r in ('editor', 'reviewer', 'publisher', 'support', 'operations', 'auditor')]}


class OperationsTests(unittest.TestCase):
    def setUp(self):
        self.db = sqlite3.connect(':memory:', check_same_thread=False)
        self.ops = Operations(self.db, config())

    def tearDown(self):
        self.db.close()

    def actor(self, role):
        return self.ops.authenticate(role * 40)

    def call(self, role, path='content/drafts', revision=0, **extra):
        return self.ops.mutate(self.actor(role), 'POST', '/internal/v1/' + path, dict(expected_revision=revision, reason='验收', **extra), 'test-request')

    def draft(self):
        return self.call('editor', content=dict(kind='map', title='测试地图', payload={}))

    def test_auth_and_config(self):
        with self.assertRaises(Fault) as caught:
            self.ops.authenticate('wrong' * 40)
        self.assertEqual(caught.exception.status, 401)
        bad = config(); bad['operators'].append(bad['operators'][0])
        with self.assertRaises(ValueError):
            identities(bad)

    def test_permissions_cannot_publish_or_forge_operator(self):
        with self.assertRaises(Fault) as caught:
            self.call('editor', 'content/releases')
        self.assertEqual(caught.exception.status, 403)
        with self.assertRaises(Fault) as caught:
            self.call('publisher', 'content/releases')
        self.assertEqual(caught.exception.status, 501)
        with self.assertRaises(Fault):
            self.call('editor', operator_id='publisher')
        self.assertEqual(self.db.execute('SELECT COUNT(*) FROM ops_audit').fetchone()[0], 0)

    def test_review_edit_and_conflict(self):
        row = self.draft(); identity = row['id']
        row = self.call('editor', f'content/drafts/{identity}/submit', 1)
        self.assertEqual(row['status'], 'in_review')
        with self.assertRaises(Fault):
            self.call('editor', f'proposals/{identity}/review', 2, decision='approved')
        row = self.call('reviewer', f'proposals/{identity}/review', 2, decision='approved')
        self.assertEqual(row['status'], 'approved')
        data = dict(expected_revision=3, reason='修改需重新审核', content=row['content'])
        updated = self.ops.mutate(self.actor('editor'), 'PUT', '/internal/v1/content/drafts/' + identity, data, 'edit')
        self.assertEqual(updated['status'], 'draft')
        with self.assertRaises(Fault) as caught:
            self.ops.mutate(self.actor('editor'), 'PUT', '/internal/v1/content/drafts/' + identity, data, 'edit')
        self.assertEqual(caught.exception.code, 'REVISION_CONFLICT')
        self.assertEqual(self.ops.row(identity)['revision'], 4)

    def test_reject_and_audit(self):
        row = self.draft(); identity = row['id']
        self.call('editor', f'content/drafts/{identity}/submit', 1)
        self.call('reviewer', f'proposals/{identity}/review', 2, decision='rejected')
        audit = self.ops.read(self.actor('auditor'), '/internal/v1/audit')
        self.assertEqual(len(audit['entries']), 3)
        self.assertEqual(audit['entries'][0]['after_hash'], audit['entries'][1]['before_hash'])
        self.assertNotIn('token', json.dumps(audit))
        with self.assertRaises(Fault):
            self.ops.read(self.actor('editor'), '/internal/v1/audit')
        with self.assertRaises(Fault):
            self.ops.read(self.actor('support'), '/internal/v1/content/drafts')

    def test_transaction_rolls_back_when_audit_fails(self):
        self.db.execute("CREATE TRIGGER audit_failure BEFORE INSERT ON ops_audit BEGIN SELECT RAISE(ABORT,'test'); END")
        with self.assertRaises(sqlite3.Error):
            self.draft()
        self.assertEqual(self.db.execute('SELECT COUNT(*) FROM ops_drafts').fetchone()[0], 0)

    def test_incomplete_map_cannot_release(self):
        row = self.draft()
        self.call('editor', f"content/drafts/{row['id']}/submit", 1)
        self.call('reviewer', f"proposals/{row['id']}/review", 2, decision='approved')
        with self.assertRaises(Fault) as caught:
            self.call('publisher', 'content/releases', 3, draft_id=row['id'])
        self.assertEqual(caught.exception.code, 'RELEASE_ADAPTER_UNAVAILABLE')
        self.assertEqual(self.ops.row(row['id'])['status'], 'approved')

    def test_http_boundaries(self):
        server = HTTPServer(('127.0.0.1', 0), Handler); server.operations = self.ops
        thread = threading.Thread(target=server.serve_forever, daemon=True); thread.start()
        base = f'http://127.0.0.1:{server.server_port}'
        try:
            with urllib.request.urlopen(base) as response:
                self.assertIn('frame-ancestors', response.headers['Content-Security-Policy'])
                self.assertIn('内容后台', response.read().decode())
            for headers, expected in [({}, 401), ({'Authorization': 'Bearer ' + 'editor' * 40, 'Origin': 'https://evil.invalid'}, 403), ({'Host': 'evil.invalid'}, 403)]:
                with self.assertRaises(urllib.error.HTTPError) as caught:
                    urllib.request.urlopen(urllib.request.Request(base + '/internal/v1/me', headers=headers))
                self.assertEqual(caught.exception.code, expected)
            with urllib.request.urlopen(urllib.request.Request(base + '/internal/v1/me', headers={'Authorization': 'Bearer ' + 'editor' * 40})) as response:
                self.assertEqual(json.load(response)['data']['operator_id'], 'editor')
        finally:
            server.shutdown(); thread.join(); server.server_close()

    def test_support_projection_and_audit(self):
        game = sqlite3.connect(':memory:')
        game.executescript("CREATE TABLE fw_starts(match,world,started,week,rule,state); INSERT INTO fw_starts VALUES('match1','world1',100,'2026-10-05','v1','committed'); CREATE TABLE fw_profiles(player); INSERT INTO fw_profiles VALUES('player1'); CREATE TABLE fw_wallet_entries(match,player,delta); INSERT INTO fw_wallet_entries VALUES('match1','player1','9'); CREATE TABLE feedback(feedback_id,body);")
        self.ops.game_db = game
        try:
            summary = self.ops.read(self.actor('support'), '/internal/v1/matches/match1')
            self.assertEqual(summary['state'], 'committed')
            ledger = self.ops.read(self.actor('support'), '/internal/v1/players/player1/ledgers')
            self.assertEqual(ledger['wallet_entries'][0]['delta'], '9')
            with self.assertRaises(Fault):
                self.ops.read(self.actor('editor'), '/internal/v1/matches/match1')
            self.assertEqual(len(self.ops.read(self.actor('auditor'), '/internal/v1/audit')['entries']), 2)
        finally:
            game.close()


if __name__ == '__main__':
    unittest.main()
