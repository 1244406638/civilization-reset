import copy
import hashlib
import json
import os
import sqlite3
import tempfile
import threading
import unittest
from contextlib import closing
from urllib.request import Request, urlopen
from urllib.error import HTTPError
from app import LocalServer
from result_inbox import ResultInbox

MATCH = '11111111-1111-4111-8111-111111111111'

def preview(player='p', score=60):
    data = dict(match_id=MATCH, actor_id=player, outcome='victory', objective_completed=True,
                score=score, score_breakdown=dict(victory=40, objective=20, public_task=score-60, memory=0, trick=0),
                proposed_collection_coin_delta='0', proposed_codex_unlocks=[], frozen_tick=6000)
    data['digest'] = hashlib.sha256(json.dumps(data, ensure_ascii=False, separators=(',', ':')).encode()).hexdigest()
    return data

def event(*rows):
    return dict(event='results.frozen', match_id=MATCH, world_id='development-main', previews=list(rows or [preview()]))

class InboxTests(unittest.TestCase):
    def database(self, path=':memory:'):
        db=sqlite3.connect(path)
        db.execute('CREATE TABLE IF NOT EXISTS world_profiles(player_id TEXT,world_id TEXT)')
        db.executemany('INSERT INTO world_profiles VALUES(?,?)',[('p','development-main'),('q','development-main')]);db.commit()
        return db

    def test_ten_deliveries_and_reopen_preserve_one_result(self):
        with tempfile.TemporaryDirectory() as root:
            path=os.path.join(root,'state.db')
            with closing(self.database(path)) as db:
                inbox=ResultInbox(db)
                for _ in range(10):inbox.receive(event())
                self.assertEqual(db.execute('SELECT count(*) FROM result_inbox').fetchone()[0],1)
                saved=inbox.read(MATCH,'p');self.assertTrue(saved['durable']);self.assertEqual(saved['state'],'pending')
            with closing(sqlite3.connect(path)) as db:
                self.assertEqual(ResultInbox(db).read(MATCH,'p'),saved)
                self.assertIsNone(ResultInbox(db).read(MATCH,'other'))

    def test_conflict_rejects_entire_batch_and_records_once(self):
        with closing(self.database()) as db:
            inbox=ResultInbox(db);inbox.receive(event())
            for _ in range(10):
                with self.assertRaisesRegex(ValueError,'RESULT_DIGEST_CONFLICT'):inbox.receive(event(preview('q'),preview('p',64)))
            self.assertIsNone(inbox.read(MATCH,'q'));self.assertEqual(inbox.read(MATCH,'p')['preview']['score'],60)
            self.assertEqual(db.execute('SELECT count(*) FROM result_inbox_conflicts').fetchone()[0],1)

    def test_database_failure_rolls_back_batch_and_retry_works(self):
        with closing(self.database()) as db:
            inbox=ResultInbox(db)
            db.execute("CREATE TRIGGER fail_second BEFORE INSERT ON result_inbox WHEN NEW.player_id='q' BEGIN SELECT RAISE(ABORT,'injected disk failure'); END")
            with self.assertRaises(sqlite3.Error):inbox.receive(event(preview(),preview('q')))
            self.assertIsNone(inbox.read(MATCH,'p'));self.assertIsNone(inbox.read(MATCH,'q'))
            db.execute('DROP TRIGGER fail_second');inbox.receive(event(preview(),preview('q')))
            self.assertEqual(db.execute('SELECT count(*) FROM result_inbox').fetchone()[0],2)

    def test_unknown_profile_bad_digest_duplicate_player_no_partial_write(self):
        with closing(self.database()) as db:
            inbox=ResultInbox(db)
            bad=preview();bad['score']=100
            for rows in ([preview(),preview('unknown')],[bad],[preview(),preview()]):
                with self.assertRaises(ValueError):inbox.receive(event(*rows))
            self.assertEqual(db.execute('SELECT count(*) FROM result_inbox').fetchone()[0],0)

    def test_invalid_world_or_batch_rejected(self):
        with closing(self.database()) as db:
            inbox=ResultInbox(db)
            for body in ({**event(),'world_id':'formal'},{**event(),'previews':[]},{**event(),'match_id':'bad'}):
                with self.assertRaises(ValueError):inbox.receive(body)

    def test_read_detached_and_no_reward_tables(self):
        with closing(self.database()) as db:
            inbox=ResultInbox(db);inbox.receive(event());inbox.read(MATCH,'p')['preview']['score']=0
            self.assertEqual(inbox.read(MATCH,'p')['preview']['score'],60)
            self.assertEqual({r[0] for r in db.execute("SELECT name FROM sqlite_master WHERE type='table'")},{'world_profiles','result_inbox','result_inbox_conflicts','contribution_inbox'})

    def test_authenticated_http_query_survives_api_restart_without_room(self):
        with tempfile.TemporaryDirectory() as root:
            for cycle in range(2):
                server=LocalServer(('127.0.0.1',0),os.path.join(root,'state.db'))
                thread=threading.Thread(target=server.serve_forever,daemon=True);thread.start()
                def call(path, body=None, token=None):
                    request=Request('http://127.0.0.1:'+str(server.server_port)+path,data=json.dumps(body).encode() if body is not None else None)
                    if token:request.add_header('Authorization','Bearer '+token)
                    try:
                        with urlopen(request,timeout=3) as reply:return reply.status,json.load(reply)
                    except HTTPError as error:return error.code,json.load(error)
                try:
                    _,login=call('/dev/login',{'acknowledge_test_mode':True,'policy_version':'local-test-v1','resume_key':'1'*64})
                    token=login['token']
                    if cycle==0:
                        _,context=call('/character/context',{'server_id':'local-1'},token)
                        status,_=call('/characters',{'server_id':'local-1','session_handle':context['session_handle'],'mutation_id':'inbox-role','appearance_id':'appearance_male_01','normalized_name':'结果验证'},token)
                        self.assertEqual(status,200)
                        player=server.world_roles(login['account_id'],'development-main')[0]['player_id']
                        server.receive_results(event(preview(player)))
                    status,reply=call('/v1/matches/'+MATCH+'/result',token=token)
                    self.assertEqual(status,200);self.assertTrue(reply['data']['durable']);self.assertEqual(reply['data']['preview']['actor_id'],player)
                    self.assertEqual(call('/v1/matches/'+MATCH+'/result')[0],401)
                    self.assertNotEqual(call('/v1/matches/'+MATCH+'/result',{},token)[0],200)
                finally:server.shutdown();server.server_close();thread.join()

if __name__=='__main__':unittest.main()
