import json,sqlite3,tempfile,threading,unittest
from pathlib import Path
from datetime import datetime,timezone
from contribution_eligibility import ContributionEligibility
from result_inbox import ResultInbox
from test_result_inbox import preview,event

class ContributionTests(unittest.TestCase):
    def setUp(self):
        self.db=sqlite3.connect(':memory:');self.q=ContributionEligibility(self.db)
    def tearDown(self):self.db.close()
    def reserve(self,match='m',stamp=0,**kw):return self.q.reserve(match,'formal-world',['a'],stamp,formal=True,started=True,loaded=True,**kw)
    def test_daily_limit_and_duplicate_stable(self):
        for i in range(12):self.assertEqual(self.reserve(str(i)),{'a':i<10})
        for _ in range(10):self.assertEqual(self.reserve('0'),{'a':True})
        self.assertEqual(self.db.execute('SELECT count(*) FROM contribution_eligibility WHERE eligible=1').fetchone()[0],10)
    def test_beijing_midnight_resets_and_worlds_share_account_quota(self):
        before=int(datetime(2026,10,8,15,59,59,tzinfo=timezone.utc).timestamp()*1000)
        for i in range(10):self.reserve(str(i),before)
        self.assertFalse(self.q.reserve('x','another-world',['a'],before,formal=True,started=True,loaded=True)['a'])
        self.assertTrue(self.reserve('tomorrow',before+1000)['a'])
    def test_conflicting_roster_or_timestamp_is_not_overwritten(self):
        self.reserve()
        with self.assertRaises(ValueError):self.reserve(stamp=1)
        with self.assertRaises(ValueError):self.q.reserve('m','formal-world',['a','b'],0,formal=True,started=True,loaded=True)
        self.assertEqual(self.db.execute('SELECT count(*) FROM contribution_eligibility').fetchone()[0],1)
    def test_test_world_and_unstarted_or_unloaded_do_not_consume(self):
        self.assertFalse(self.q.reserve('m','development-main',['a'],0,formal=False,started=True,loaded=True)['a'])
        for started,loaded in [(False,True),(True,False)]:
            with self.assertRaises(ValueError):self.q.reserve('m','w',['a'],0,formal=True,started=started,loaded=loaded)
        self.assertEqual(self.db.execute('SELECT count(*) FROM contribution_eligibility').fetchone()[0],0)
    def test_concurrent_reservations_never_exceed_ten_and_survive_reopen(self):
        with tempfile.TemporaryDirectory() as root:
            path=str(Path(root)/'q.db');db=sqlite3.connect(path);ContributionEligibility(db);db.close();errors=[]
            def run(i):
                db=sqlite3.connect(path)
                try:ContributionEligibility(db).reserve(str(i),'w',['a'],0,formal=True,started=True,loaded=True)
                except Exception as error:errors.append(str(error))
                finally:db.close()
            threads=[threading.Thread(target=run,args=(i,)) for i in range(20)]
            for t in threads:t.start()
            for t in threads:t.join()
            self.assertEqual(errors,[])
            db=sqlite3.connect(path)
            try:self.assertEqual(db.execute('SELECT sum(eligible),count(*) FROM contribution_eligibility').fetchone(),(10,20))
            finally:db.close()
    def test_evidence_atomic_dedup_conflict_and_no_public_leak(self):
        self.db.execute('CREATE TABLE world_profiles(player_id TEXT,world_id TEXT)');self.db.execute("INSERT INTO world_profiles VALUES('p','development-main')");self.db.commit()
        inbox=ResultInbox(self.db);payload=event();payload['contribution']={'scope':'development','facts':[{'actor_id':'p','active_ms':30000,'rooms':['A','B'],'public_nodes':[],'story_instances':[],'victory':True}],'calculation':{'total':0,'allocations':{'p':0}}}
        self.db.execute("CREATE TRIGGER fail_evidence BEFORE INSERT ON contribution_inbox BEGIN SELECT RAISE(ABORT,'injected'); END")
        with self.assertRaises(sqlite3.Error):inbox.receive(payload)
        self.assertEqual(self.db.execute('SELECT count(*) FROM result_inbox').fetchone()[0],0)
        self.db.execute('DROP TRIGGER fail_evidence')
        for _ in range(10):inbox.receive(payload)
        self.assertEqual(self.db.execute('SELECT count(*) FROM contribution_inbox').fetchone()[0],1)
        self.assertNotIn('contribution',inbox.read(payload['match_id'],'p'))
        payload['contribution']['facts'][0]['active_ms']=0
        with self.assertRaisesRegex(ValueError,'RESULT_DIGEST_CONFLICT'):inbox.receive(payload)
        self.assertEqual(json.loads(self.db.execute('SELECT body FROM contribution_inbox').fetchone()[0])['facts'][0]['active_ms'],30000)

if __name__=='__main__':unittest.main()
