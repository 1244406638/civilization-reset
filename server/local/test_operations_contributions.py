import json
import sqlite3
import unittest
import threading
import urllib.request
import urllib.error
from http.server import HTTPServer
from operations_server import Handler
from operations import Fault, Operations
from test_operations import config
from test_formal_world import FormalWorldStore, DIRECTORY, STAMP, BODY, start, result


class ContributionQueries(unittest.TestCase):
    def setUp(self):
        self.game = sqlite3.connect(':memory:', check_same_thread=False)
        self.admin = sqlite3.connect(':memory:', check_same_thread=False)
        self.store = FormalWorldStore(self.game, DIRECTORY, lambda: STAMP + 300000)
        self.store.provision('account-private', 's1', 'p', BODY)
        self.ops = Operations(self.admin, config(), self.game)
        self.actor = self.ops.authenticate('support' * 40)

    def tearDown(self):
        self.game.close()
        self.admin.close()

    def read(self, kind='players', identity='p'):
        return self.ops.read(self.actor, f'/internal/v1/{kind}/{identity}/contributions')

    def test_actual_settlement_projection_read_only_and_audit(self):
        self.store.started(start())
        self.store.commit(result())
        before = self.game.total_changes
        self.game.execute('PRAGMA query_only=ON')
        personal = self.read()
        world = self.read('worlds', 'world-main')
        self.assertEqual(personal['entries'][0]['points'], 1)
        self.assertTrue(personal['entries'][0]['eligible'])
        self.assertFalse(personal['entries'][0]['refunded'])
        self.assertEqual(world['total_points'], 1)
        self.assertEqual(world['entries'][0]['started_at_ms'], STAMP)
        self.assertEqual(self.game.total_changes, before)
        audit = list(self.admin.execute('SELECT body FROM ops_audit'))
        self.assertEqual(len(audit), 2)
        for private in ('account-private', 'active_ms', 'story_instances', 'token'):
            self.assertNotIn(private, json.dumps([personal,world,audit]))

    def test_empty_unknown_pending_and_permissions(self):
        self.assertEqual(self.read()['entries'], [])
        self.assertEqual(self.read('worlds', 'world-main')['total_points'], 0)
        for kind in ('players', 'worlds'):
            with self.assertRaises(Fault) as caught:
                self.read(kind, 'unknown')
            self.assertEqual(caught.exception.status, 404)
        self.store.started(start())
        self.assertIsNone(self.read()['entries'][0]['points'])
        for role in ('editor','reviewer','publisher','operations','auditor'):
            with self.assertRaises(Fault) as caught:
                self.ops.read(self.ops.authenticate(role*40), '/internal/v1/players/p/contributions')
            self.assertEqual(caught.exception.status, 403)
        self.ops.game_db = None
        with self.assertRaises(Fault) as caught:
            self.read()
        self.assertEqual(caught.exception.status, 503)

    def test_limit_total_and_world_isolation(self):
        # Fixture inserts cover the bounded read projection, not gameplay validation.
        for i in range(105):
            self.store.started(start('m'+str(i)))
            self.store.commit(result('m'+str(i)))
        self.store.provision('other', 's3', 'q', BODY)
        self.assertEqual(len(self.read()['entries']), 100)
        self.assertEqual(self.read()['entries'][0]['match_id'], 'm104')
        world = self.read('worlds','world-main')
        self.assertEqual(len(world['entries']), 100)
        self.assertEqual(world['total_points'], 10)
        self.assertEqual(self.read('worlds','world-other')['entries'], [])
        self.assertFalse(self.read()['entries'][0]['eligible'])

    def test_audit_failure_does_not_return_and_game_unchanged(self):
        before = self.game.total_changes
        self.admin.execute("CREATE TRIGGER fail BEFORE INSERT ON ops_audit BEGIN SELECT RAISE(ABORT,'test'); END")
        with self.assertRaises(sqlite3.Error):
            self.read()
        self.assertEqual(self.game.total_changes,before)

    def test_aborted_refund_and_http(self):
        self.store.started(start())
        self.store.abort('m')
        self.store.abort('m')
        row = self.read()['entries'][0]
        self.assertEqual(row['match_state'], 'aborted')
        self.assertEqual(row['points'], 0)
        self.assertTrue(row['refunded'])
        server = HTTPServer(('127.0.0.1',0), Handler)
        server.operations = self.ops
        thread = threading.Thread(target=server.serve_forever,daemon=True)
        thread.start()
        base = f'http://127.0.0.1:{server.server_port}'
        opener = urllib.request.build_opener(urllib.request.ProxyHandler({}))
        try:
            path = '/internal/v1/players/p/contributions'
            headers = {'Authorization':'Bearer '+'support'*40}
            with opener.open(urllib.request.Request(base+path,headers=headers)) as response:
                self.assertEqual(json.load(response)['data']['entries'],[row])
            for suffix,code in [('?after=1',400),('/invalid',404)]:
                with self.assertRaises(urllib.error.HTTPError) as caught:
                    opener.open(urllib.request.Request(base+path+suffix,headers=headers))
                self.assertEqual(caught.exception.code,code)
            self.game.execute('DROP TABLE fw_contributions')
            with self.assertRaises(urllib.error.HTTPError) as caught:
                opener.open(urllib.request.Request(base+'/internal/v1/worlds/world-main/contributions',headers=headers))
            self.assertEqual(caught.exception.code,503)
        finally:
            server.shutdown();thread.join();server.server_close()


if __name__ == '__main__':
    unittest.main()
