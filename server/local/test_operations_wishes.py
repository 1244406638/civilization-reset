import json
import sqlite3
import threading
import unittest
import urllib.request
import urllib.error
from datetime import datetime, timezone
from http.server import HTTPServer
from operations import Operations, Fault
from operations_server import Handler
from wishes import Wishes
from test_operations import config


class WishSummaryTests(unittest.TestCase):
    def setUp(self):
        self.game = sqlite3.connect(':memory:', check_same_thread=False)
        self.admin = sqlite3.connect(':memory:', check_same_thread=False)
        self.wishes = Wishes(self.game)
        self.ops = Operations(self.admin, config(), self.game)
        self.actor = self.ops.authenticate('editor'*40)
        self.stamp = datetime(2026,10,11,16,0,tzinfo=timezone.utc).timestamp()

    def tearDown(self):
        self.game.close(); self.admin.close()

    def submit(self, key, stamp=None, category='story'):
        return self.wishes.submit('private-account',key*32,
            {'text':'私人原文：给我金币','category':category},self.stamp if stamp is None else stamp)

    def test_dates_duplicates_counts_and_no_private_data(self):
        self.submit('a',self.stamp-1)
        receipt=self.submit('b')
        self.submit('b')
        self.submit('c',category='npc')
        self.wishes.transition(receipt['wish_id'],'aggregated',self.stamp)
        before=self.game.total_changes
        self.game.execute('PRAGMA query_only=ON')
        data=self.ops.wish_summary(self.actor,'2026-10-12','2026-10-12')
        self.assertEqual(data['total'],2)
        self.assertEqual(data['entries'],[
            dict(day='2026-10-12',category='npc',status='received',count=1),
            dict(day='2026-10-12',category='story',status='aggregated',count=1)])
        self.assertEqual(self.ops.wish_summary(self.actor,'2026-10-11','2026-10-12')['total'],3)
        self.assertEqual(before,self.game.total_changes)
        output=json.dumps([data,list(self.admin.execute('SELECT body FROM ops_audit'))],ensure_ascii=False)
        for text in ('私人原文','给我金币','private-account',receipt['wish_id']):
            self.assertNotIn(text,output)

    def test_permissions_empty_dates_and_missing_storage(self):
        for role in ('editor','reviewer','operations'):
            self.assertEqual(self.ops.wish_summary(self.ops.authenticate(role*40),'2026-10-01','2026-10-31')['total'],0)
        for role in ('support','auditor','publisher'):
            with self.assertRaises(Fault) as caught:
                self.ops.wish_summary(self.ops.authenticate(role*40),'2026-10-01','2026-10-01')
            self.assertEqual(caught.exception.status,403)
        for first,last in [('2026-02-30','2026-03-01'),('2026-10-12','2026-10-11'),('2026-10-01','2026-11-01'),('20261001','2026-10-01'),(None,'2026-10-01')]:
            with self.assertRaises(Fault) as caught:
                self.ops.wish_summary(self.actor,first,last)
            self.assertEqual(caught.exception.status,400)
        self.ops.game_db=None
        with self.assertRaises(Fault) as caught:
            self.ops.wish_summary(self.actor,'2026-10-01','2026-10-01')
        self.assertEqual(caught.exception.status,503)

    def test_audit_failure_and_invalid_stored_category(self):
        self.submit('a')
        self.admin.execute("CREATE TRIGGER fail BEFORE INSERT ON ops_audit BEGIN SELECT RAISE(ABORT,'test'); END")
        with self.assertRaises(sqlite3.Error):
            self.ops.wish_summary(self.actor,'2026-10-12','2026-10-12')
        self.assertEqual(self.game.execute('SELECT status FROM wishes').fetchone()[0],'received')
        self.game.execute('UPDATE wishes SET body=?',(json.dumps({'category':'unknown'}),))
        self.game.commit()
        with self.assertRaises(Fault) as caught:
            self.ops.wish_summary(self.actor,'2026-10-12','2026-10-12')
        self.assertEqual(caught.exception.status,503)

    def test_http_query_validation_and_no_rewards(self):
        self.submit('a')
        server=HTTPServer(('127.0.0.1',0),Handler);server.operations=self.ops
        thread=threading.Thread(target=server.serve_forever,daemon=True);thread.start()
        opener=urllib.request.build_opener(urllib.request.ProxyHandler({}))
        base=f'http://127.0.0.1:{server.server_port}/internal/v1/wishes/summary'
        headers={'Authorization':'Bearer '+'editor'*40}
        try:
            with opener.open(urllib.request.Request(base+'?from=2026-10-12&to=2026-10-12',headers=headers)) as response:
                self.assertEqual(json.load(response)['data']['total'],1)
            for query in ('','?from=2026-10-12','?from=2026-10-12&to=2026-10-12&to=2026-10-12','?from=2026-10-12&to=2026-10-12&text=x'):
                with self.assertRaises(urllib.error.HTTPError) as caught:
                    opener.open(urllib.request.Request(base+query,headers=headers))
                self.assertEqual(caught.exception.code,400)
            self.assertEqual(self.game.execute('SELECT count(*) FROM wish_audit').fetchone()[0],0)
            self.assertEqual(self.game.execute('SELECT status FROM wishes').fetchone()[0],'received')
        finally:
            server.shutdown();thread.join();server.server_close()


if __name__ == '__main__':unittest.main()
