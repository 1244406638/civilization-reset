import json
import sqlite3
import tempfile
import unittest
import threading
from pathlib import Path
from urllib.request import Request, urlopen
from urllib.error import HTTPError
from unittest.mock import patch
from feedback import FeedbackStore, FeedbackConflict
from app import LocalServer

def payload(text='问题描述'):
    return dict(category='other', text=text, match_id=None, error_id=None, client_build=1,
                device_summary=dict(platform='WindowsPlayer', os='Windows'))

class FeedbackTests(unittest.TestCase):
    def test_persistence_idempotence_isolation(self):
        with tempfile.TemporaryDirectory() as d:
            path=Path(d)/'qa.sqlite';db=sqlite3.connect(path);store=FeedbackStore(db)
            first=store.submit('a','a'*32,payload())
            self.assertEqual(store.submit('a','a'*32,payload()),first)
            with self.assertRaises(FeedbackConflict):store.submit('a','a'*32,payload('changed'))
            self.assertNotEqual(store.submit('b','a'*32,payload()),first);db.close()
            db=sqlite3.connect(path)
            self.assertEqual(FeedbackStore(db).submit('a','a'*32,payload()),first)
            self.assertEqual(db.execute('SELECT count(*) FROM feedback').fetchone()[0],2);db.close()

    def test_validation_and_rollback(self):
        db=sqlite3.connect(':memory:');store=FeedbackStore(db)
        bad=[payload(''),payload(' '*4),payload('字'*501),payload('\ud800'),payload('Bearer fake-secret'),payload('access_token: fake'),dict(payload(),account_id='other'),dict(payload(),client_build=True),dict(payload(),device_summary={'os':'Windows','platform':'PC','token':'secret'}),dict(payload(),category=[])]
        for data in bad:
            with self.subTest(data=repr(data)), self.assertRaises(ValueError):store.submit('a','a'*32,data)
        self.assertEqual(db.execute('SELECT count(*) FROM feedback').fetchone()[0],0)
        store.submit('a','a'*32,payload('😀'*500))
        db.execute("CREATE TRIGGER fail_feedback BEFORE INSERT ON feedback BEGIN SELECT RAISE(ABORT,'failure'); END")
        with self.assertRaises(sqlite3.Error):store.submit('a','b'*32,payload())
        self.assertEqual(db.execute('SELECT count(*) FROM feedback').fetchone()[0],1);db.close()

    def test_http_auth_errors_and_no_token_storage(self):
        with LocalServer(('127.0.0.1',0)) as server:
            thread=threading.Thread(target=server.serve_forever,daemon=True);thread.start()
            def call(path,data,token=None,key='a'*32):
                req=Request('http://127.0.0.1:'+str(server.server_port)+path,json.dumps(data,ensure_ascii=False).encode(),headers={'Content-Type':'application/json','Idempotency-Key':key,**({'Authorization':'Bearer '+token} if token else {})})
                try:
                    with urlopen(req,timeout=4) as r:return r.status,json.load(r)
                except HTTPError as e:return e.code,json.load(e)
            try:
                token=call('/dev/login',{'acknowledge_test_mode':True,'policy_version':'local-test-v1'})[1]['token']
                self.assertEqual(call('/v1/feedback',payload())[0],401)
                first=call('/v1/feedback',payload(),token);self.assertEqual(first[0],200)
                self.assertEqual(call('/v1/feedback',payload(),token)[1]['data'],first[1]['data'])
                self.assertEqual(call('/v1/feedback',payload('changed'),token)[0],409)
                self.assertEqual(call('/v1/feedback',payload(token),token)[0],400)
                self.assertEqual(call('/v1/feedback?x=1',payload(),token)[0],400)
                self.assertEqual(call('/v1/feedback',payload(),token,'bad')[0],400)
                with patch.object(server.feedback,'submit',side_effect=sqlite3.OperationalError()):self.assertEqual(call('/v1/feedback',payload(),token)[0],503)
                stored=server.db.execute('SELECT body FROM feedback').fetchall()
                self.assertEqual(len(stored),1);self.assertNotIn(token,str(stored))
            finally:server.shutdown();thread.join()

if __name__=='__main__':unittest.main()
