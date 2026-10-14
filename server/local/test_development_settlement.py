import hashlib,json,sqlite3,tempfile,unittest
from pathlib import Path
from result_inbox import ResultInbox
from development_settlement import DevelopmentSettlement,encoded
from test_result_inbox import preview,MATCH

OTHER='22222222-2222-4222-8222-222222222222'
def sample(player='p',match=MATCH,coin='9',victory=True):
    p=preview(player);p['match_id']=match;p['proposed_collection_coin_delta']=coin if victory else '0';p['proposed_codex_unlocks']=['C001'] if victory else [];p['outcome']='victory' if victory else 'eliminated'
    p['digest']=hashlib.sha256(json.dumps({k:v for k,v in p.items() if k!='digest'},ensure_ascii=False,separators=(',',':')).encode()).hexdigest();return p

def handoff(*rows):
    rows=list(rows or [sample()]);return {'event':'results.frozen','match_id':rows[0]['match_id'],'world_id':'development-main','previews':rows,'contribution':{'scope':'development','facts':[{'actor_id':p['actor_id']} for p in rows],'calculation':{'total':0,'allocations':{p['actor_id']:0 for p in rows}}}}

def start(rows):return {'event':'match.started','match_id':rows['match_id'],'world_id':'development-main','started_ms':0,'players':[p['actor_id'] for p in rows['previews']]}

class SettlementTests(unittest.TestCase):
    def setUp(self):self.db=self.open();self.inbox=ResultInbox(self.db);self.s=DevelopmentSettlement(self.db)
    def tearDown(self):self.db.close()
    def open(self,path=':memory:'):
        db=sqlite3.connect(path);db.execute('CREATE TABLE IF NOT EXISTS world_profiles(player_id TEXT,world_id TEXT)')
        db.executemany('INSERT INTO world_profiles VALUES(?,?)',[('p','development-main'),('q','development-main')]);db.commit();return db
    def prepare(self,rows=None):
        rows=rows or handoff();self.s.started(start(rows));self.inbox.receive(rows);return rows
    def count(self,table):return self.db.execute('SELECT count(*) FROM '+table).fetchone()[0]
    def test_ten_retries_credit_once_and_all_six_records_exist(self):
        rows=self.prepare()
        for _ in range(10):self.inbox.receive(rows);self.s.commit(MATCH)
        self.assertEqual(self.db.execute('SELECT balance FROM development_wallets').fetchone()[0],'9')
        for table in ('development_results','development_wallet_entries','development_codex','development_scores','development_contributions','development_outbox'):self.assertEqual(self.count(table),1)
        self.assertEqual(self.s.read(MATCH,'p')['collection_coin_delta'],'9');self.assertIsNone(self.s.read(MATCH,'q'))
    def test_outbox_failure_rolls_back_every_reward_then_retries(self):
        self.prepare(handoff(sample(),sample('q')))
        self.db.execute("CREATE TRIGGER fail_outbox BEFORE INSERT ON development_outbox WHEN NEW.player_id='q' BEGIN SELECT RAISE(ABORT,'injected'); END")
        with self.assertRaises(sqlite3.Error):self.s.commit(MATCH)
        for table in ('development_results','development_wallets','development_wallet_entries','development_codex','development_scores','development_contributions','development_outbox'):self.assertEqual(self.count(table),0)
        self.db.execute('DROP TRIGGER fail_outbox');self.assertTrue(self.s.commit(MATCH));self.assertEqual(self.count('development_results'),2)
    def test_old_results_without_start_never_backfilled(self):
        self.inbox.receive(handoff());self.s.recover();self.assertFalse(self.s.commit(MATCH));self.assertEqual(self.count('development_wallets'),0)
    def test_digest_conflict_preserves_already_committed_reward(self):
        self.prepare();self.s.commit(MATCH)
        with self.assertRaises(ValueError):self.inbox.receive(handoff(sample(coin='18')))
        self.assertEqual(self.db.execute('SELECT balance FROM development_wallets').fetchone()[0],'9');self.assertEqual(self.s.read(MATCH,'p')['collection_coin_delta'],'9')
    def test_failed_player_no_reward_and_repeat_codex_is_not_new_unlock(self):
        self.prepare(handoff(sample(),sample('q',victory=False)));self.s.commit(MATCH)
        self.assertEqual(self.s.read(MATCH,'q')['collection_coin_delta'],'0');self.assertEqual(self.s.read(MATCH,'q')['codex_unlocked'],[])
        self.prepare(handoff(sample(match=OTHER)));self.s.commit(OTHER)
        self.assertEqual(self.s.read(OTHER,'p')['codex_unlocked'],[]);self.assertEqual(self.count('development_codex'),1)
        self.assertEqual(self.db.execute("SELECT balance FROM development_wallets WHERE player_id='p'").fetchone()[0],'18')
    def test_start_conflict_and_formal_world_rejected(self):
        event=start(handoff());self.s.started(event)
        with self.assertRaises(ValueError):self.s.started({**event,'players':['q']})
        with self.assertRaises(ValueError):self.s.started({**event,'world_id':'formal'})
    def test_missing_batch_member_cannot_commit(self):
        self.s.started(start(handoff(sample(),sample('q'))));self.inbox.receive(handoff());self.assertFalse(self.s.commit(MATCH));self.assertEqual(self.count('development_results'),0)
    def test_restart_recovers_pending_then_preserves_committed(self):
        with tempfile.TemporaryDirectory() as root:
            path=str(Path(root)/'state.db');db=self.open(path);inbox=ResultInbox(db);s=DevelopmentSettlement(db);rows=handoff();s.started(start(rows));inbox.receive(rows);db.close()
            for _ in range(2):
                db=sqlite3.connect(path);s=DevelopmentSettlement(db);s.recover();self.assertEqual(s.read(MATCH,'p')['collection_coin_delta'],'9');self.assertEqual(db.execute('SELECT balance FROM development_wallets').fetchone()[0],'9');db.close()
    def test_invalid_reward_rolls_back_valid_peer(self):
        self.prepare(handoff(sample(),sample('q',coin='-1')))
        with self.assertRaises(ValueError):self.s.commit(MATCH)
        self.assertEqual(self.count('development_results'),0);self.assertEqual(self.count('development_wallet_entries'),0)

    def test_lobby_summary_is_scoped_read_only_and_distinguishes_pending(self):
        empty=self.s.lobby_summary('p');self.assertEqual(empty['balance'],'0');self.assertEqual(empty['results'],[])
        self.assertEqual(self.count('development_wallets'),0)
        self.prepare();pending=self.s.lobby_summary('p')
        self.assertEqual(pending['results'][0]['state'],'pending');self.assertEqual(pending['results'][0]['collection_coin_delta'],'0')
        self.assertEqual(self.s.lobby_summary('q')['results'],[])
        self.s.commit(MATCH);value=self.s.lobby_summary('p')
        self.assertEqual(value['balance'],'9');self.assertEqual(value['codex_ids'],['C001']);self.assertEqual(value['results'][0]['state'],'committed')
        self.assertEqual(self.s.lobby_summary('p'),value);self.assertEqual(self.count('development_wallet_entries'),1)

    def test_notifications_scoped_idempotent_and_read_failure(self):
        self.prepare();self.s.commit(MATCH)
        self.assertEqual(self.s.notifications('p')['unread_count'],1);self.assertEqual(self.s.notifications('q')['items'],[])
        self.assertIsNone(self.s.read_notification('q',MATCH))
        self.db.execute("CREATE TRIGGER deny_read BEFORE INSERT ON development_notification_reads BEGIN SELECT RAISE(ABORT,'test'); END")
        with self.assertRaises(sqlite3.Error):self.s.read_notification('p',MATCH)
        self.assertEqual(self.s.notifications('p')['unread_count'],1)
        self.db.execute('DROP TRIGGER deny_read')
        for _ in range(3):self.assertEqual(self.s.read_notification('p',MATCH)['unread_count'],0)
        self.assertTrue(DevelopmentSettlement(self.db).notifications('p')['items'][0]['read'])
        self.assertEqual(self.count('development_wallet_entries'),1)

    def test_notification_pagination_keeps_older_unread_accessible(self):
        for i in range(23):
            body=encoded({'result':{'collection_coin_delta':'0','score':0}})
            self.db.execute('INSERT INTO development_outbox VALUES(?,?,?)',(str(i),'p',body))
        self.db.commit();first=self.s.notifications('p');second=self.s.notifications('p',int(first['next_cursor']))
        self.assertEqual(len(first['items']),20);self.assertEqual(len(second['items']),3)
        self.assertEqual(first['unread_count'],23);self.assertIsNone(second['next_cursor'])

    def test_live_weekly_best_ten_and_history(self):
        from datetime import datetime,timezone,timedelta
        stamp=int(datetime(2026,10,12,tzinfo=timezone(timedelta(hours=8))).timestamp()*1000)
        profiles={p:dict(display_name=p,base_avatar_id='appearance_female_01') for p in ('p','q')}
        def add(match,player,score,when):
            self.db.execute('INSERT INTO development_starts VALUES(?,?)',(match,encoded({'started_ms':when})))
            self.db.execute('INSERT INTO development_results VALUES(?,?,?,?)',(match,player,'fixture',encoded({'score':score,'outcome':'victory','score_breakdown':{'public_task':4}})))
        for i in range(10):add(str(i),'p',50,stamp+i)
        add('low','p',1,stamp+20);add('peer','q',60,stamp+30);add('prior','p',100,stamp-1)
        value=self.s.weekly_ranking(profiles,'p','2026-10-12',0,1)
        self.assertEqual(value['scope'],'development');self.assertEqual(value['self']['total_score'],500)
        self.assertEqual(value['self']['victory_count'],10);self.assertEqual(value['next_cursor'],1)
        self.assertEqual(self.s.weekly_ranking(profiles,'p','2026-10-12',1,1)['entries'][0]['player_id'],'q')
        self.assertEqual(self.s.weekly_ranking(profiles,'p','2026-10-05')['self']['total_score'],100)
        self.assertEqual(self.s.weekly_ranking(profiles,'p','2026-10-19')['entries'],[])
        with self.assertRaises(ValueError):self.s.weekly_ranking(profiles,'p','2026-10-13')
        with self.assertRaises(ValueError):self.s.weekly_ranking(profiles,'p','2026-10-12',100)
        self.assertEqual(self.count('development_wallet_entries'),0)

if __name__=='__main__':unittest.main()
