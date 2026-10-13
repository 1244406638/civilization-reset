from contextlib import closing
import copy
import hashlib
import json
import sqlite3
import tempfile
import threading
import unittest
from pathlib import Path
from datetime import datetime, timezone
from formal_world import FormalWorldStore, FIELDS, calendar

DIRECTORY={'s1':'world-main','s2':'world-main','s3':'world-other'}
STAMP=int(datetime(2026,10,11,15,59,0,tzinfo=timezone.utc).timestamp()*1000) # Sunday 23:59 Shanghai
BODY={'display_name':'玩家甲','appearance':{'outfit_id':'initial'},'owned_outfits':['initial','blue']}
def preview(match='m',player='p',public=4,victory=True):
    parts=dict(victory=40 if victory else 0,objective=20,public_task=public,memory=2 if victory else 0,trick=0)
    p=dict(match_id=match,actor_id=player,outcome='victory' if victory else 'eliminated',objective_completed=True,score=sum(parts.values()),score_breakdown=parts,proposed_collection_coin_delta='2' if victory else '0',proposed_codex_unlocks=['C001'] if victory else [],frozen_tick=6000)
    p['digest']=hashlib.sha256(json.dumps({k:p[k] for k in FIELDS},ensure_ascii=False,separators=(',',':')).encode()).hexdigest();return p

def result(match='m',players=('p',),public=4,victory=True):
    return dict(event='results.frozen',match_id=match,world_id='world-main',previews=[preview(match,p,public,victory) for p in players],contribution=dict(scope='formal',calculation={'ignored':True},facts=[dict(actor_id=p,active_ms=30000,rooms=['A','B'],public_nodes=[],story_instances=[],victory=victory) for p in players]))

def start(match='m',players=('p',),stamp=STAMP):return dict(event='match.started',match_id=match,world_id='world-main',started_ms=stamp,players=list(players))

def era_config(revision=1,threshold=2,released=False):
    titles=['开天','补天与逐日','文明曙光','春秋战国','秦汉','三国','隋唐宋','元明清','近现代']
    return dict(revision=revision,eras=[dict(era_id=f'E{i:03}',title=title,threshold=0 if i==0 else threshold if i==1 else None,released=i==0 or i==1 and released,map_ids=['M001'] if i==0 else ['M002'] if i==1 else [],story_preview='测试故事预告' if i==1 else '') for i,title in enumerate(titles)])

class FormalTests(unittest.TestCase):
    def test_fractional_room_activity_handoff_commits(self):
        import os,subprocess
        node=os.environ.get('CR_ROOM_NODE')
        if not node:self.skipTest('pinned Node required')
        here=Path(__file__).resolve().parent
        room=here/'room' if (here/'room/contribution.ts').is_file() else here.parent/'room'
        script="""
import {ContributionEvidence} from '%s';
import {RoundResults} from '%s';
const c=new ContributionEvidence(['p']);
for(let i=0;i<700;i++)c.activity('p',i*50+.125,49.999,6000,6000);
c.publicTask('p','Q001');
const r=new RoundResults('fractional',['p']);r.publicTask('p','Q001');
r.freeze([{id:'p',alive:true,online:true,accepted:true,memory:4,stories:[]}]);
console.log(JSON.stringify({event:'results.frozen',match_id:'fractional',world_id:'world-main',previews:[r.preview('p')],contribution:{scope:'formal',facts:c.freeze([{id:'p',victory:true,stories:[]}]),calculation:{}}}));
"""%((room/'contribution.ts').as_uri(),(room/'results.ts').as_uri())
        event=json.loads(subprocess.check_output([node,'--input-type=module','-e',script],text=True,timeout=15))
        self.assertEqual(event['contribution']['facts'][0]['active_ms'],34999)
        self.s.started(start('fractional',stamp=self.now));self.now+=300000
        for _ in range(10):self.s.commit(event)
        self.assertEqual(self.s.profile('a','s1')['collection_coin_balance'],'4')
        self.assertEqual(self.s.result('fractional','p')['world_contribution'],1)
    def setUp(self):
        self.db=sqlite3.connect(':memory:');self.now=STAMP;self.s=FormalWorldStore(self.db,DIRECTORY,lambda:self.now)
        self.s.provision('a','s1','p',BODY)
    def tearDown(self):self.db.close()
    def test_initial_role_atomic_rollback_and_existing_entitlements(self):
        self.db.execute("CREATE TRIGGER reject_initial_wallet BEFORE INSERT ON fw_wallets BEGIN SELECT RAISE(ABORT, 'fixture'); END")
        with self.assertRaises(sqlite3.IntegrityError):self.s.create_initial_role('fresh','s1','测试玩家','appearance_female_01')
        self.assertEqual(self.db.execute("SELECT count(*) FROM fw_profiles WHERE account='fresh'").fetchone()[0],0)
        self.db.execute('DROP TRIGGER reject_initial_wallet')
        first=self.s.create_initial_role('fresh','s1','测试玩家','appearance_female_01')
        self.db.execute('UPDATE fw_wallets SET balance=? WHERE player=?',('9',first['role']['player_id']));self.db.commit()
        second=self.s.create_initial_role('fresh','s2','不同昵称','appearance_male_01')
        self.assertEqual(second['kind'],'existing');self.assertEqual(first['role'],second['role'])
        self.assertEqual(self.s.profile('fresh','s2')['collection_coin_balance'],'9')
        self.assertEqual(first['role']['entitlements'],['local-initial'])
    def finish(self,match='m',public=4,victory=True):
        self.s.started(start(match,stamp=self.now));self.now+=300000;self.s.commit(result(match,public=public,victory=victory))
    def test_world_progress_preparing_release_rollback_and_idempotence(self):
        self.s.configure_eras('world-main',era_config())
        self.assertEqual(self.s.world_progress('a','world-main')['total_points'],0)
        self.finish('m1');self.finish('m2')
        for _ in range(10):self.s.commit(result('m2'))
        waiting=self.s.world_progress('a','world-main')
        self.assertEqual(waiting['total_points'],2);self.assertEqual(waiting['content_state'],'preparing')
        self.assertEqual(waiting['current_era_id'],'E000');self.assertEqual(waiting['opened_maps'],['M001'])
        self.assertEqual(sum(r['points'] for r in waiting['recent_contributions']),2)
        self.s.configure_eras('world-main',era_config(2,released=True))
        opened=self.s.world_progress('a','world-main')
        self.assertEqual(opened['current_era_id'],'E001');self.assertEqual(opened['content_state'],'configuration_required')
        self.assertIsNone(opened['next_threshold']);self.assertEqual(opened['opened_maps'],['M001','M002'])
        self.s.configure_eras('world-main',era_config())
        self.assertEqual(self.s.world_progress('a','world-main'),opened)
        self.s.configure_eras('world-main',era_config(3,threshold=5000,released=False))
        stable=self.s.world_progress('a','world-main')
        self.assertEqual(stable['current_era_id'],'E001');self.assertEqual(stable['total_points'],2)
        self.assertEqual(self.db.execute('SELECT count(*) FROM fw_era_opened').fetchone()[0],2)
        reopened=FormalWorldStore(self.db,DIRECTORY,lambda:self.now)
        self.assertEqual(reopened.world_progress('a','world-main'),stable)
        with tempfile.TemporaryDirectory() as root:
            path=str(Path(root)/'world.db')
            with closing(sqlite3.connect(path)) as disk:self.db.backup(disk)
            with closing(sqlite3.connect(path)) as disk:
                recovered=FormalWorldStore(disk,DIRECTORY,lambda:self.now)
                self.assertEqual(recovered.world_progress('a','world-main'),stable)

    def test_world_configuration_and_identity_fail_closed(self):
        with self.assertRaisesRegex(ValueError,'WORLD_CONFIG_REQUIRED'):self.s.world_progress('a','world-main')
        for change in ['threshold','order','revision']:
            config=era_config()
            if change=='threshold':config['eras'][1]['threshold']=0
            if change=='order':config['eras'].reverse()
            if change=='revision':config['revision']=True
            with self.assertRaises(ValueError):self.s.configure_eras('world-main',config)
        self.s.configure_eras('world-main',era_config())
        with self.assertRaisesRegex(ValueError,'ERA_CONFIG_CONFLICT'):self.s.configure_eras('world-main',era_config(threshold=3))
        with self.assertRaisesRegex(ValueError,'PROFILE_NOT_FOUND'):self.s.world_progress('outsider','world-main')
        with self.assertRaisesRegex(ValueError,'WORLD_NOT_FOUND'):self.s.world_progress('a','development-main')

    def test_world_opening_is_in_same_result_transaction(self):
        self.s.configure_eras('world-main',era_config(threshold=1,released=True))
        self.s.started(start());self.now+=300000
        self.db.execute("CREATE TRIGGER fail_era BEFORE INSERT ON fw_era_opened WHEN NEW.era='E001' BEGIN SELECT RAISE(ABORT,'injected'); END")
        with self.assertRaises(sqlite3.IntegrityError):self.s.commit(result())
        self.assertEqual(self.s.world_progress('a','world-main')['total_points'],0)
        self.assertIsNone(self.s.result('m','p'))
        self.db.execute('DROP TRIGGER fail_era');self.db.commit();self.s.commit(result())
        self.assertEqual(self.s.world_progress('a','world-main')['current_era_id'],'E001')

    def test_same_world_profile_wallet_codex_and_rank_from_two_independent_connections(self):
        with tempfile.TemporaryDirectory() as root:
            path=str(Path(root)/'central.db');a=sqlite3.connect(path);b=sqlite3.connect(path)
            try:
                x=FormalWorldStore(a,DIRECTORY,lambda:self.now);y=FormalWorldStore(b,DIRECTORY,lambda:self.now)
                x.provision('a','s1','p',BODY);x.appearance('a','s1',1,{'outfit_id':'blue'},'op')
                self.assertEqual(x.profile('a','s1'),y.profile('a','s2'))
                with self.assertRaisesRegex(ValueError,'VERSION_CONFLICT'):y.appearance('a','s2',1,{'outfit_id':'initial'},'new')
                self.assertEqual(y.appearance('a','s2',1,{'outfit_id':'blue'},'op')['revision'],2)
                with self.assertRaisesRegex(ValueError,'IDEMPOTENCY_CONFLICT'):y.appearance('a','s2',2,{'outfit_id':'initial'},'op')
                x.started(start());self.now+=300000;y.commit(result())
                self.assertEqual(x.profile('a','s1'),y.profile('a','s2'));self.assertEqual(x.profile('a','s1')['collection_coin_balance'],'2')
                self.assertEqual(x.leaderboard('a','s1','2026-10-05'),y.leaderboard('a','s2','2026-10-05'))
                x.provision('a','s3','other',BODY);self.assertEqual(x.profile('a','s3')['collection_coin_balance'],'0')
                with self.assertRaisesRegex(ValueError,'PROFILE_NOT_FOUND'):x.profile('foreign','s1')
            finally:a.close();b.close()
            with closing(sqlite3.connect(path)) as reopened:
                self.assertEqual(FormalWorldStore(reopened,DIRECTORY).profile('a','s2')['codex_unlocked'],['C001'])
    def test_no_start_unloaded_empty_bot_unknown_foreign_and_early_result_rejected(self):
        with self.assertRaisesRegex(ValueError,'LOADED_START_REQUIRED'):self.s.commit(result())
        for ids in ([],['bot'],['p','bot']):
            with self.assertRaises(ValueError):self.s.started(start(players=ids))
        self.assertEqual(self.db.execute('SELECT count(*) FROM fw_starts').fetchone()[0],0)
        self.s.started(start())
        with self.assertRaisesRegex(ValueError,'ROUND_NOT_FROZEN'):self.s.commit(result())
        self.now+=300000
        with self.assertRaisesRegex(ValueError,'LOADED_START_REQUIRED'):self.s.commit(result(players=['other']))
        self.assertEqual(self.db.execute('SELECT count(*) FROM fw_scores').fetchone()[0],0)
    def test_repeated_settlement_conflict_and_atomic_rollback(self):
        self.s.started(start());self.now+=300000
        self.db.execute("CREATE TRIGGER fail_outbox BEFORE INSERT ON fw_outbox BEGIN SELECT RAISE(ABORT,'injected'); END")
        with self.assertRaises(sqlite3.IntegrityError):self.s.commit(result())
        for table in ['fw_results','fw_wallets','fw_wallet_entries','fw_codex','fw_scores','fw_contributions','fw_outbox']:
            self.assertEqual(self.db.execute('SELECT count(*) FROM '+table).fetchone()[0],0,table)
        self.db.execute('DROP TRIGGER fail_outbox')
        for _ in range(10):self.s.commit(result())
        self.assertEqual(self.s.profile('a','s2')['collection_coin_balance'],'2')
        self.assertEqual(self.db.execute('SELECT count(*) FROM fw_scores').fetchone()[0],1)
        with self.assertRaisesRegex(ValueError,'RESULT_DIGEST_CONFLICT'):self.s.commit(result(public=8))
        self.assertEqual(self.db.execute('SELECT count(*) FROM fw_conflicts').fetchone()[0],1)
    def test_limit_is_contribution_not_reward_or_rank_and_client_time_is_rejected(self):
        self.now=STAMP-3600000
        for i in range(11):self.finish('m'+str(i))
        self.assertEqual(self.db.execute('SELECT sum(eligible) FROM fw_eligibility').fetchone()[0],10)
        self.assertEqual(self.s.profile('a','s1')['collection_coin_balance'],'22')
        self.assertEqual(self.db.execute('SELECT count(*) FROM fw_scores').fetchone()[0],11)
        self.assertEqual(self.db.execute("SELECT points FROM fw_contributions WHERE match='m10'").fetchone()[0],0)
        with self.assertRaises(ValueError):self.s.started(dict(start('future'),client_time=9999999999999))
        with self.assertRaises(ValueError):self.s.commit(dict(result('m10'),client_time=0))
    def test_cross_week_start_belongs_previous_week_and_rule_versions_isolated(self):
        self.finish();self.assertEqual(calendar(self.now)[1],'2026-10-12')
        self.assertIsNone(self.s.leaderboard('a','s1')['self'])
        self.assertEqual(self.s.leaderboard('a','s1','2026-10-05')['self']['total_score'],66)
        next_rule=FormalWorldStore(self.db,DIRECTORY,lambda:self.now,'fd1-score-2')
        self.assertIsNone(next_rule.leaderboard('a','s1','2026-10-05')['self'])
    def test_best_ten_low_eleventh_does_not_refresh_achievement_time(self):
        self.now=STAMP-7200000
        for i in range(10):self.finish('m'+str(i),public=20)
        before=self.s.leaderboard('a','s1','2026-10-05')['self'];self.finish('low',public=0,victory=False)
        after=self.s.leaderboard('a','s2','2026-10-05')['self']
        self.assertEqual(before,after);self.assertEqual(after['total_score'],820)
    def test_top100_pagination_self_outside_and_snapshot_metadata(self):
        for i in range(104):self.s.provision('account'+str(i),'s1','p'+str(i).zfill(3),{**BODY,'base_avatar_id':'appearance_female_01'})
        players=['p'+str(i).zfill(3) for i in range(104)]+['p']
        with self.db:
            for i,player in enumerate(players):
                self.db.execute('INSERT INTO fw_scores(match,world,player,week,rule,score,victory,public_score,started,committed) VALUES(?,?,?,?,?,?,?,?,?,?)',('match'+player,'world-main',player,'2026-10-05',self.s.rule,60 if i<104 else 0,1 if i<104 else 0,0,STAMP,STAMP))
        seen=[]
        for cursor in (0,20,40,60,80):
            page=self.s.leaderboard('a','s1','2026-10-05',cursor,20)
            self.assertEqual(page['self']['rank'],105)
            self.assertEqual(page['next_cursor'],cursor+20 if cursor<80 else None)
            self.assertEqual(page['entries'][0]['avatar_summary']['base_avatar_id'],'appearance_female_01')
            self.assertEqual(page['week_end_at']-page['week_start_at'],7*24*3600000)
            self.assertEqual(page['current_week_key'],'2026-10-05')
            seen.extend(e['player_id'] for e in page['entries'])
        self.assertEqual(len(set(seen)),100)
        self.assertEqual(len(self.s.leaderboard('a','s1','2026-10-05',95,20)['entries']),5)
        self.assertEqual(page['updated_at'],STAMP);self.now+=1000
        newer=self.s.leaderboard('a','s1','2026-10-05')
        self.assertEqual(newer['updated_at'],STAMP);self.assertEqual(newer['generated_at'],self.now)

    def test_best_ten_selection_and_achievement_replay_ties(self):
        self.s.provision('b','s1','q',BODY)
        with self.db:
            for player in ('p','q'):
                for i in range(11):
                    self.db.execute('INSERT INTO fw_scores(match,world,player,week,rule,score,victory,public_score,started,committed) VALUES(?,?,?,?,?,?,?,?,?,?)',(player+str(i),'world-main',player,'2026-10-05',self.s.rule,60,int(i>0),4 if i>0 else 20,STAMP+i,STAMP+i))
        result=self.s.leaderboard('a','s1','2026-10-05')
        self.assertEqual([e['player_id'] for e in result['entries']],['p','q'])
        own=result['self'];self.assertEqual((own['total_score'],own['victory_count'],own['public_task_score']),(600,10,40))
        self.assertEqual(own['achieved_at'],STAMP+10)
        with self.db:self.db.execute('INSERT INTO fw_scores(match,world,player,week,rule,score,victory,public_score,started,committed) VALUES(?,?,?,?,?,?,?,?,?,?)',('later','world-main','p','2026-10-05',self.s.rule,60,1,4,STAMP+50,STAMP+100))
        self.assertEqual(self.s.leaderboard('a','s1','2026-10-05')['self'],own)
        rebuilt=FormalWorldStore(self.db,DIRECTORY,lambda:self.now)
        self.assertEqual(rebuilt.leaderboard('a','s2','2026-10-05')['self'],own)

    def test_abort_compensation_once_no_score_and_active_seat_guard(self):
        self.s.started(start())
        with self.assertRaisesRegex(ValueError,'ACTIVE_FORMAL_MATCH'):self.s.started(start('second'))
        self.s.abort('m');self.s.abort('m');self.assertEqual(self.db.execute('SELECT count(*) FROM fw_refunds').fetchone()[0],1)
        self.now+=300000
        with self.assertRaisesRegex(ValueError,'MATCH_ABORTED'):self.s.commit(result())
        self.s.started(start('second',stamp=self.now));self.now+=300000;self.s.commit(result('second'))
        with self.assertRaisesRegex(ValueError,'ALREADY_COMMITTED'):self.s.abort('second')
    def test_aborted_result_is_durable_idempotent_and_never_rewards_or_ranks(self):
        self.s.started(start())
        for _ in range(10):self.s.abort('m')
        saved=self.s.result('m','p')
        self.assertEqual(saved['outcome'],'aborted');self.assertEqual(saved['score'],0)
        self.assertEqual(saved['collection_coin_delta'],'0');self.assertEqual(saved['codex_unlocked'],[])
        with tempfile.TemporaryDirectory() as directory:
            path=Path(directory)/'aborted.sqlite3'
            with closing(sqlite3.connect(path)) as disk:self.db.backup(disk)
            with closing(sqlite3.connect(path)) as reopened:
                self.assertEqual(saved,FormalWorldStore(reopened,DIRECTORY).result('m','p'))
        self.assertIsNone(self.s.result('m','stranger'))
        for table in ('fw_results','fw_outbox','fw_refunds'):
            self.assertEqual(self.db.execute('SELECT count(*) FROM '+table).fetchone()[0],1)
        for table in ('fw_wallet_entries','fw_codex','fw_scores','fw_contributions'):
            self.assertEqual(self.db.execute('SELECT count(*) FROM '+table).fetchone()[0],0)
        self.assertEqual(self.s.leaderboard('a','s1')['entries'],[])

    def test_abort_notification_failure_rolls_back_result_and_refund(self):
        self.s.started(start())
        self.db.execute("CREATE TRIGGER fail_abort BEFORE INSERT ON fw_outbox BEGIN SELECT RAISE(ABORT,'injected'); END")
        with self.assertRaises(sqlite3.IntegrityError):self.s.abort('m')
        self.assertIsNone(self.s.result('m','p'))
        self.assertEqual(self.db.execute('SELECT count(*) FROM fw_refunds').fetchone()[0],0)
        self.assertEqual(self.db.execute("SELECT state FROM fw_starts WHERE match='m'").fetchone()[0],'started')
        self.db.execute('DROP TRIGGER fail_abort');self.s.abort('m')
        self.assertEqual(self.s.result('m','p')['outcome'],'aborted')

    def test_midnight_and_invalid_values(self):
        self.assertEqual(calendar(STAMP+60000),('2026-10-12','2026-10-12'))
        for fields in ({'players':[]},{'world_id':'development-main'},{'started_ms':True}):
            with self.assertRaises(ValueError):self.s.started(dict(start(),**fields))
        for week in ('2026-10-06','bad','2026-1-5'):
            with self.assertRaises(ValueError):self.s.leaderboard('a','s1',week)
        with self.assertRaisesRegex(ValueError,'OUTFIT_NOT_OWNED'):self.s.appearance('a','s1',1,{'outfit_id':'unowned'},'bad')
    def test_concurrent_duplicate_start_and_settle(self):
        with tempfile.TemporaryDirectory() as root:
            path=str(Path(root)/'central.db')
            with closing(sqlite3.connect(path)) as db:FormalWorldStore(db,DIRECTORY).provision('a','s1','p',BODY)
            errors=[]
            def run():
                try:
                    with closing(sqlite3.connect(path,timeout=10)) as db:
                        store=FormalWorldStore(db,DIRECTORY,lambda:STAMP+300000);store.started(start());store.commit(result())
                except Exception as e:errors.append(e)
            workers=[threading.Thread(target=run) for _ in range(8)]
            for w in workers:w.start()
            for w in workers:w.join()
            self.assertEqual(errors,[])
            with closing(sqlite3.connect(path)) as db:
                self.assertEqual(db.execute('SELECT count(*) FROM fw_scores').fetchone()[0],1)
                self.assertEqual(db.execute('SELECT balance FROM fw_wallets').fetchone()[0],'2')


    def test_contribution_weighted_allocation_and_rank_tie_order(self):
        self.s.provision('b','s2','q',dict(BODY,display_name='玩家乙'))
        self.s.started(start(players=['p','q']));self.now+=300000
        event=result(players=['p','q']);facts=event['contribution']['facts']
        facts[0]['public_nodes']=['Q001'];facts[0]['story_instances']=['story-one']
        facts[1]['public_nodes']=['Q002','Q003'];facts[1]['victory']=False
        event['previews'][1]=preview(player='q',public=8,victory=False)
        self.s.commit(event)
        self.assertEqual(self.s.result('m','p')['world_contribution'],2)
        self.assertEqual(self.s.result('m','q')['world_contribution'],1)
        self.assertEqual(self.db.execute('SELECT points FROM fw_contributions').fetchone()[0],3)
        self.assertEqual(self.s.leaderboard('b','s2','2026-10-05')['self']['rank'],2)
        self.s.started(start('tie',players=['p','q'],stamp=self.now));self.now+=300000
        self.s.commit(result('tie',players=['p','q']))
        self.assertEqual(self.s.leaderboard('a','s1','2026-10-12')['entries'][0]['player_id'],'p')
    def test_new_beijing_day_resets_only_contribution_quota(self):
        self.now=STAMP-3600000
        for i in range(10):self.finish('before'+str(i))
        self.now=STAMP+60000;self.finish('after')
        self.assertEqual(self.db.execute("SELECT eligible FROM fw_eligibility WHERE match='after'").fetchone()[0],1)
        self.assertEqual(self.db.execute('SELECT count(DISTINCT day) FROM fw_eligibility').fetchone()[0],2)
    def test_digest_bad_freeze_and_invalid_fact_never_change_ledger(self):
        self.s.started(start());self.now+=300000
        bad=result();bad['previews'][0]['score']=99
        with self.assertRaisesRegex(ValueError,'INVALID_RESULT_DIGEST'):self.s.commit(bad)
        bad=result();bad['contribution']['facts'][0]['public_nodes']=['Q999']
        with self.assertRaisesRegex(ValueError,'INVALID_CONTRIBUTION_FACT'):self.s.commit(bad)
        self.assertEqual(self.db.execute('SELECT count(*) FROM fw_wallet_entries').fetchone()[0],0)

class OwnedRoomRecoveryTests(unittest.TestCase):
    def test_service_tick_waits_for_dead_bridge_and_retries_transaction(self):
        from app import LocalServer
        from unittest.mock import patch
        from room_bridge import RoomBridge
        import os
        if not os.environ.get('CR_ROOM_NODE'):self.skipTest('pinned Node required')
        with patch('app.configured_bridge',return_value=None):
            server=LocalServer(('127.0.0.1',0))
        try:
            server.formal_world.servers.update(DIRECTORY)
            server.formal_world.provision('a','s1','p',BODY)
            server.room_bridge=RoomBridge(os.environ['CR_ROOM_NODE'],Path(__file__).resolve().parents[1]/'room/host.ts',server.receive_results)
            server.receive_results(start(stamp=0));server.service_actions()
            self.assertEqual(server.db.execute("SELECT state FROM fw_starts WHERE match='m'").fetchone()[0],'started')
            server.room_bridge.close();self.assertTrue(server.room_bridge.reader_done.wait(2))
            server.db.execute("CREATE TRIGGER fail_recovery BEFORE INSERT ON fw_outbox BEGIN SELECT RAISE(ABORT,'injected'); END");server.db.commit()
            server.service_actions()
            self.assertFalse(server.room_bridge.exit_recovered)
            self.assertEqual(server.db.execute('SELECT count(*) FROM fw_refunds').fetchone()[0],0)
            server.db.execute('DROP TRIGGER fail_recovery');server.db.commit();server.service_actions()
            self.assertTrue(server.room_bridge.exit_recovered)
            self.assertEqual(server.db.execute("SELECT state FROM fw_starts WHERE match='m'").fetchone()[0],'aborted')
            server.service_actions();self.assertEqual(server.db.execute('SELECT count(*) FROM fw_refunds').fetchone()[0],1)
        finally:server.server_close()

    def test_restart_only_aborts_owned_started_rooms_and_refunds_once(self):
        from app import LocalServer
        from unittest.mock import patch
        with tempfile.TemporaryDirectory() as root, patch('app.configured_bridge',return_value=None):
            path=str(Path(root)/'state.db');server=LocalServer(('127.0.0.1',0),path)
            try:
                server.formal_world.servers.update(DIRECTORY)
                server.formal_world.provision('a','s1','p',BODY)
                for match in ['owned','foreign','unowned','finished']:
                    server.formal_world.provision('a-'+match,'s1','p-'+match,BODY)
                    server.formal_world.started(start(match,players=('p-'+match,),stamp=0))
                with server.db:
                    server.db.executemany('INSERT INTO owned_room_matches VALUES(?,?)', [('owned',server.room_owner),('foreign','other-node'),('finished',server.room_owner)])
                server.formal_world.commit(result('finished',players=('p-finished',)))
                owner=server.room_owner
            finally:server.server_close()
            reopened=LocalServer(('127.0.0.1',0),path)
            try:
                self.assertEqual(owner,reopened.room_owner)
                reopened.recover_owned_rooms()
                states=dict(reopened.db.execute('SELECT match,state FROM fw_starts'))
                self.assertEqual(states,dict(owned='aborted',foreign='started',unowned='started',finished='committed'))
                self.assertEqual(reopened.db.execute("SELECT count(*) FROM fw_refunds WHERE match='owned'").fetchone()[0],1)
                saved=json.loads(reopened.db.execute("SELECT body FROM fw_results WHERE match='owned'").fetchone()[0])
                self.assertEqual(saved['outcome'],'aborted');self.assertEqual(saved['collection_coin_delta'],'0')
            finally:reopened.server_close()

class FormalHttpTests(unittest.TestCase):
    def setUp(self):
        from app import LocalServer
        self.server=LocalServer(('127.0.0.1',0));self.thread=threading.Thread(target=self.server.serve_forever,daemon=True);self.thread.start()
        _,login=self.call('/dev/login',{'acknowledge_test_mode':True,'policy_version':'local-test-v1','resume_key':'a'*64})
        self.token=login['token'];sid=self.server.access_sessions[self.token];self.account=self.server.auth_sessions[sid]['account']
        self.server.formal_world=FormalWorldStore(self.server.db,DIRECTORY,lambda:STAMP+300000)
        self.server.formal_world.provision(self.account,'s1','p',BODY)
    def tearDown(self):self.server.shutdown();self.thread.join();self.server.server_close()
    def call(self,path,data=None,token=None):
        from urllib.request import Request,urlopen
        from urllib.error import HTTPError
        request=Request('http://127.0.0.1:'+str(self.server.server_port)+path,data=json.dumps(data).encode() if data is not None else None)
        if token:request.add_header('Authorization','Bearer '+token)
        try:
            with urlopen(request,timeout=3) as response:return response.status,json.load(response)
        except HTTPError as response:return response.code,json.load(response)
    def test_aborted_result_is_queryable_over_authenticated_http(self):
        match='12345678-1234-1234-1234-123456789abc'
        with self.server.db:self.server.db.execute("UPDATE fw_profiles SET body=? WHERE player='p'",(json.dumps(dict(BODY,base_avatar_id='appearance_male_01')),))
        self.call('/v1/servers/enter',{'server_id':'s1','client_build':1},self.token)
        self.server.formal_world.started(start(match));self.server.formal_world.abort(match)
        status,body=self.call('/v1/matches/'+match+'/result',token=self.token)
        self.assertEqual(status,200);self.assertEqual(body['data']['state'],'committed')
        self.assertEqual(body['data']['result']['outcome'],'aborted')
        self.assertEqual(body['data']['result']['collection_coin_delta'],'0')
        self.assertEqual(self.call('/v1/matches/'+match+'/result')[0],401)

    def test_world_http_shared_and_authenticated(self):
        self.assertEqual(self.call('/v1/worlds/world-main')[0],401)
        self.assertEqual(self.call('/v1/worlds/world-main',token=self.token)[0],503)
        self.server.formal_world.configure_eras('world-main',era_config())
        replies=[]
        for server in ('s1','s2'):
            self.call('/v1/servers/enter',{'server_id':server,'client_build':1},self.token)
            status,body=self.call('/v1/worlds/world-main',token=self.token)
            self.assertEqual(status,200);replies.append(body['data'])
        self.assertEqual(replies[0],replies[1])
        self.assertEqual(self.call('/v1/worlds/world-other',token=self.token)[0],404)
        self.assertEqual(self.call('/v1/worlds/development-main',token=self.token)[0],404)

    def test_two_server_admissions_share_authoritative_profile_and_ranking(self):
        visible=self.call('/v1/servers',token=self.token)[1]['data']['servers']
        self.assertEqual({entry['server_id'] for entry in visible},{'local-1','s1','s2'})
        reads=[]
        for server in ('s1','s2'):
            self.assertEqual(self.call('/v1/servers/enter',{'server_id':server,'client_build':1},self.token)[0],200)
            reads.append(self.call('/v1/profile/world',token=self.token)[1]['data'])
        self.assertEqual(reads[0],reads[1])
        self.server.receive_results(start());self.server.receive_results(result())
        snapshots=[]
        for server in ('s1','s2'):
            self.assertEqual(self.call('/v1/servers/enter',{'server_id':server,'client_build':1},self.token)[0],200)
            snapshots.append(self.call('/v1/profile/world',token=self.token)[1]['data'])
        self.assertEqual(snapshots[0],snapshots[1])
        self.assertEqual(self.server.server_selections[self.account]['account_id'],self.account)
        self.assertEqual(self.call('/v1/profile/world',token=self.token)[1]['data']['collection_coin_balance'],'2')
        path='/v1/leaderboards/overall?week_key=2026-10-05'
        code,body=self.call(path,token=self.token);self.assertEqual(code,200);self.assertEqual(body['data']['self']['total_score'],66)
        self.assertEqual(self.call(path)[0],401)
        self.assertEqual(self.call(path+'&client_time=0',token=self.token)[0],400)
        self.assertEqual(self.call(path+'&week_key=2026-10-12',token=self.token)[0],400)
        self.assertEqual(self.call('/v1/profile/world?account_id=other',token=self.token)[0],400)
        self.assertEqual(self.call('/v1/servers/enter',{'server_id':'unknown','client_build':1},self.token)[0],404)
        self.assertEqual(self.call('/v1/servers/enter',{'server_id':'s3','client_build':1},self.token)[0],404)
        self.assertEqual(self.call('/v1/servers/enter',{'server_id':[],'client_build':1},self.token)[0],404)

    def test_wechat_directory_cannot_enter_development_world(self):
        self.server.auth_sessions[self.server.access_sessions[self.token]]['mode']='wechat-mini'
        entries=self.call('/v1/servers',token=self.token)[1]['data']['servers']
        self.assertEqual({e['server_id'] for e in entries},{'s1','s2','s3'})
        self.assertEqual(self.call('/v1/servers/enter',{'server_id':'local-1','client_build':1},self.token)[0],404)
        self.assertEqual(self.call('/v1/servers/enter',{'server_id':'s1','client_build':1,'world_id':'development-main'},self.token)[0],400)

        self.assertEqual(self.call('/v1/servers/enter',{'server_id':'s3','client_build':1},self.token)[0],200)
        self.assertEqual(self.call('/v1/profile/roles?world_id=world-other',token=self.token)[1]['data']['roles'],[])

    def test_unfinished_match_prioritizes_original_server(self):
        self.assertEqual(self.call('/v1/servers/enter',{'server_id':'s1','client_build':1},self.token)[0],200)
        self.server.receive_results(start())
        self.assertEqual(self.call('/v1/servers',token=self.token)[1]['data']['resume_server_id'],'s1')
        response=self.call('/v1/servers/enter',{'server_id':'s2','client_build':1},self.token)
        self.assertEqual(response[0],409);self.assertEqual(response[1]['code'],'ACTIVE_MATCH_REQUIRES_RETURN')
        self.assertEqual(self.server.server_selections[self.account]['last_server_id'],'s1')
        self.server.receive_results(result())
        self.assertEqual(self.call('/v1/servers/enter',{'server_id':'s2','client_build':1},self.token)[0],200)
    def test_no_selected_formal_world_cannot_return_fake_rank(self):
        self.assertEqual(self.call('/v1/leaderboards/overall',token=self.token)[0],503)
        with self.assertRaisesRegex(ValueError,'LOADED_START_REQUIRED'):self.server.receive_results(result())
        self.assertEqual(self.server.db.execute('SELECT count(*) FROM fw_results').fetchone()[0],0)

if __name__=='__main__':unittest.main()
