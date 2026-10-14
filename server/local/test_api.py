import json
import threading
import unittest
from urllib.request import Request, urlopen
from urllib.error import HTTPError
from app import LocalServer, TutorialSimulation
import tempfile
from contextlib import closing
import os

class ApiTests(unittest.TestCase):
    @unittest.skipUnless(os.environ.get('CR_ROOM_NODE'),'pinned Node required')
    def test_match_join_receipt_http(self):
        import uuid
        token=self.auth_login('c')['token']
        context=self.request('/character/context',{'server_id':'local-1'},token)[1]
        self.assertEqual(self.request('/characters',{'server_id':'local-1','session_handle':context['session_handle'],'mutation_id':'receipt-role','appearance_id':'appearance_male_01','normalized_name':'回执测试'},token)[0],200)
        self.request('/v1/tutorial/skip',{'tutorial_version':'fd07-v1'},token)
        payload=dict(map_id='M001',protocol_version='local-test-v0',content_version='local-bundled-v1',operation_id=uuid.uuid4().hex,source_navigation_id=uuid.uuid4().hex)
        path='/v1/match/operations/'+payload['operation_id']
        self.assertEqual(self.request(path)[0],401)
        self.assertEqual(self.request(path,token=token)[1]['data']['state'],'not_received')
        results=[]
        def join():results.append(self.request('/v1/match/tickets',payload,token))
        threads=[threading.Thread(target=join) for _ in range(3)]
        for t in threads:t.start()
        for t in threads:t.join()
        self.assertEqual([x[0] for x in results],[200]*3)
        ids={x[1]['data']['ticket']['ticket_id'] for x in results};self.assertEqual(len(ids),1)
        self.assertEqual(self.request(path,token=token)[1]['data']['ticket']['ticket_id'],next(iter(ids)))
        self.assertEqual(self.request('/v1/match/tickets',dict(payload,source_navigation_id=uuid.uuid4().hex),token)[1]['code'],'OPERATION_CONFLICT')
        self.assertEqual(self.request('/v1/match/tickets',dict(payload,operation_id=uuid.uuid4().hex),token)[1]['code'],'NAVIGATION_CONSUMED')
        self.assertEqual(self.request('/v1/match/tickets',dict(payload,operation_id='bad'),token)[0],400)
        self.request('/v1/match/tickets/'+next(iter(ids)),token=token,method='DELETE')
        self.assertEqual(self.request('/v1/match/tickets',payload,token)[1]['data']['ticket']['status'],'cancelled')
        self.assertIsNone(self.request('/v1/match/current',token=token)[1]['data'])

    def test_profile_settings_auth_partial_conflict_and_failure(self):
        from unittest.mock import patch
        import sqlite3
        path='/v1/profile/settings'
        token=self.request('/dev/login',{'acknowledge_test_mode':True,'policy_version':'local-test-v1'})[1]['token']
        other=self.request('/dev/login',{'acknowledge_test_mode':True,'policy_version':'local-test-v1'})[1]['token']
        self.assertEqual(self.request(path)[0],401)
        self.assertEqual(self.request(path,{'expected_revision':0,'changed_fields':{'music_volume':.5}},method='PATCH')[0],401)
        self.assertEqual(self.request(path,token=token)[1]['data'],{'settings':{},'revision':0})
        result=self.request(path,{'expected_revision':0,'changed_fields':{'music_volume':.5}},token,method='PATCH')
        self.assertEqual(result[0],200);self.assertEqual(result[1]['data']['revision'],1)
        self.assertEqual(self.request(path,{'expected_revision':0,'changed_fields':{'quality':'high'}},token,method='PATCH')[1]['code'],'VERSION_CONFLICT')
        result=self.request(path,{'expected_revision':1,'changed_fields':{'quality':'high'}},token,method='PATCH')
        self.assertEqual(result[1]['data']['settings'],{'music_volume':.5,'quality':'high'})
        self.assertEqual(self.request(path,token=other)[1]['data']['settings'],{})
        for data in ({'expected_revision':2,'changed_fields':{'vibration':1}},{'expected_revision':2,'changed_fields':{'music_volume':True}},{}):
            self.assertEqual(self.request(path,data,token,method='PATCH')[0],400)
        self.assertEqual(self.request(path+'?account_id=other',token=token)[0],400)
        with patch.object(self.server.profile_settings,'patch',side_effect=sqlite3.OperationalError('test')):
            self.assertEqual(self.request(path,{'expected_revision':2,'changed_fields':{'vibration':True}},token,method='PATCH')[1]['code'],'SETTINGS_UNAVAILABLE')
        self.assertEqual(self.request(path,token=token)[1]['data']['revision'],2)
        self.request('/v1/auth/session',token=token,method='DELETE')
        self.assertEqual(self.request(path,token=token)[0],401)

    def test_announcements_auth_reads_and_errors(self):
        from unittest.mock import patch
        from pathlib import Path
        from datetime import datetime, timezone, timedelta
        token=self.auth_login('d')['token'];other=self.auth_login('e')['token']
        with tempfile.TemporaryDirectory() as directory:
            path=Path(directory)/'news.json';now=datetime.now(timezone.utc)
            item={'announcement_id':'test-1','title':'测试','body':'正文','priority':1,'starts_at':(now-timedelta(days=1)).isoformat(),'ends_at':(now+timedelta(days=1)).isoformat(),'version':1,'min_client_build':1}
            path.write_text(json.dumps([item]),encoding='utf-8')
            with patch.dict(os.environ,{'CR_ANNOUNCEMENTS_CONFIG':str(path)}):
                self.assertEqual(self.request('/v1/announcements')[0],401)
                self.assertEqual(self.request('/v1/announcements',token=token)[1]['data']['unread_count'],1)
                for query in ['?cursor=','?client_build=0','?client_build=1&client_build=2','?owner=other','?cursor=nope']:
                    self.assertEqual(self.request('/v1/announcements'+query,token=token)[0],400)
                for _ in range(2):self.assertEqual(self.request('/v1/announcements/test-1/read',{'version':1,'client_build':1},token)[0],200)
                self.assertEqual(self.request('/v1/announcements',token=other)[1]['data']['unread_count'],1)
                self.assertEqual(self.request('/v1/announcements/test-1/read',{'version':2,'client_build':1},token)[0],409)
                self.assertEqual(self.request('/v1/announcements/missing/read',{'version':1,'client_build':1},token)[0],404)
                path.write_text('invalid',encoding='utf-8')
                self.assertEqual(self.request('/v1/announcements',token=token)[0],503)

    def test_server_selection_survives_restart(self):
        with tempfile.TemporaryDirectory() as directory:
            state=os.path.join(directory,'state.sqlite3')
            for cycle in range(2):
                server=LocalServer(('127.0.0.1',0),state);thread=threading.Thread(target=server.serve_forever,daemon=True);thread.start()
                def call(path,data=None,token=None):
                    request=Request('http://127.0.0.1:'+str(server.server_port)+path,data=json.dumps(data).encode() if data is not None else None)
                    if token:request.add_header('Authorization','Bearer '+token)
                    with urlopen(request,timeout=2) as response:return json.load(response)
                try:
                    login=call('/dev/login',{'acknowledge_test_mode':True,'policy_version':'local-test-v1','resume_key':'8'*64})
                    if cycle==0:
                        call('/v1/servers/enter',{'server_id':'local-1','client_build':1},login['token'])
                    else:
                        data=call('/v1/servers',token=login['token'])['data']
                        self.assertEqual(data['last_server_id'],'local-1');self.assertEqual(data['last_world_id'],'development-main')
                finally:server.shutdown();server.server_close();thread.join()

    def test_server_admission_and_fresh_status(self):
        from unittest.mock import patch
        login=self.auth_login('7');token=login['token']
        self.assertEqual(self.request('/v1/servers')[0],401)
        data=self.request('/v1/servers',token=token)[1]['data']
        self.assertEqual(data['servers'][0]['world_id'],'development-main')
        request={'server_id':'local-1','client_build':1}
        self.assertEqual(self.request('/v1/servers/enter',{**request,'world_id':'forged'},token)[0],400)
        self.assertEqual(self.request('/v1/servers/enter',{**request,'server_id':'hidden'},token)[0],404)
        with tempfile.TemporaryDirectory() as directory,patch.dict(os.environ,{'CR_SERVER_CONFIG':os.path.join(directory,'catalog.json')}):
            config=os.environ['CR_SERVER_CONFIG']
            self.assertEqual(self.request('/v1/servers',token=token)[0],503)
            for state in ('normal','busy','full','maintenance','coming_soon'):
                with open(config,'w') as f:json.dump({'status':state},f)
                reply=self.request('/v1/servers/enter',request,token)
                self.assertEqual(reply[0],200 if state in ('normal','busy') else 409)
                if state not in ('normal','busy'):
                    for route in ('/character/context','/characters','/character/enter'):self.assertEqual(self.request(route,{'server_id':'local-1'},token)[0],409)
            with open(config,'w') as f:json.dump({'min_client_build':2},f)
            self.assertEqual(self.request('/v1/servers/enter',request,token)[1]['code'],'CLIENT_UPGRADE_REQUIRED')
            for invalid in ({'status':'unknown'},{'min_client_build':True},{'world_id':'hidden'}):
                with open(config,'w') as f:json.dump(invalid,f)
                self.assertEqual(self.request('/v1/servers',token=token)[0],503)
        last=self.request('/v1/servers',token=token)[1]['data']
        self.assertEqual(last['last_server_id'],'local-1');self.assertEqual(last['last_world_id'],'development-main')
        before=dict(self.server.server_selections)
        with patch.object(self.server,'persist',side_effect=OSError('test failure')):
            self.assertEqual(self.request('/v1/servers/enter',request,token)[1]['code'],'SAVE_FAILED')
        self.assertEqual(before,self.server.server_selections)

    def auth_login(self,key):
        status,value=self.request('/dev/login',{'acknowledge_test_mode':True,'policy_version':'local-test-v1','resume_key':key*64})
        self.assertEqual(status,200)
        return value

    def test_auth_rotation_and_replay(self):
        first=self.auth_login('3')
        self.assertEqual(first['expires_in'],900);self.assertAlmostEqual(first['refresh_expires_in'],604800,delta=2)
        self.assertLessEqual(first['refresh_expires_in'],604800)
        status,reply=self.request('/v1/auth/refresh',{'refresh_token':first['refresh_token']})
        self.assertEqual(status,200);second=reply['data']
        self.assertEqual(second['session_id'],first['session_id']);self.assertEqual(second['account_id'],first['account_id'])
        self.assertNotEqual(second['access_token'],first['access_token']);self.assertNotEqual(second['refresh_token'],first['refresh_token'])
        self.assertEqual(self.request('/v1/auth/refresh',{'refresh_token':first['refresh_token']})[0],401)
        self.assertEqual(self.request('/servers',token=first['token'])[0],200)
        self.assertEqual(self.request('/servers',token=second['token'])[0],200)

    def test_auth_replacement_and_logout_preserve_growth(self):
        first=self.auth_login('4');account=first['account_id']
        before=dict(self.server.roles)
        second=self.auth_login('4');self.assertEqual(second['account_id'],account)
        self.assertEqual(self.request('/servers',token=first['token'])[1]['error'],'SESSION_REPLACED')
        self.assertEqual(self.request('/character/context',{'server_id':'local-1'},first['token'])[0],401)
        self.assertEqual(self.request('/v1/auth/refresh',{'refresh_token':first['refresh_token']})[1]['code'],'SESSION_REPLACED')
        # Logging out the superseded device must not revoke the current device.
        self.assertEqual(self.request('/v1/auth/session',token=first['token'],method='DELETE')[0],200)
        self.assertEqual(self.request('/servers',token=second['token'])[0],200)
        for _ in range(2):self.assertTrue(self.request('/v1/auth/session',token=second['token'],method='DELETE')[1]['data']['logged_out'])
        self.assertEqual(self.request('/servers',token=second['token'])[0],401)
        self.assertEqual(self.request('/v1/auth/refresh',{'refresh_token':second['refresh_token']})[0],401)
        self.assertEqual(before,self.server.roles)

    def test_auth_expiry_and_protocol(self):
        first=self.auth_login('5');clock=self.server.auth_clock;start=clock()
        try:
            self.server.auth_clock=lambda:start+901
            self.assertEqual(self.request('/servers',token=first['token'])[0],401)
            second=self.request('/v1/auth/refresh',{'refresh_token':first['refresh_token']})[1]['data']
            self.assertLess(second['refresh_expires_in'],604800)
            self.server.auth_clock=lambda:start+604801
            self.assertEqual(self.request('/v1/auth/refresh',{'refresh_token':second['refresh_token']})[0],401)
        finally:self.server.auth_clock=clock
        self.assertEqual(self.request('/v1/auth/mini-session',{'platform_code':'not-a-real-platform-credential'})[0],503)
        self.assertEqual(self.request('/v1/auth/refresh',{'refresh_token':{}})[0],401)

    def test_auth_agreements(self):
        first=self.auth_login('6');token=first['token']
        self.assertEqual(self.request('/v1/account/agreements',{},token)[1]['code'],'AGREEMENT_REQUIRED')
        accepted={'terms':'local-test-v1','privacy':'local-test-v1'}
        for _ in range(2):self.assertEqual(self.request('/v1/account/agreements',{'agreement_versions':accepted},token)[1]['data']['agreement_versions'],accepted)
        self.assertEqual(self.server.agreements[first['account_id']],accepted)
        self.assertEqual(self.request('/v1/account/agreements',{'agreement_versions':accepted},'unknown')[0],401)

    def test_auth_contract_concurrent_refresh_and_old_logout(self):
        first=self.auth_login('9')
        self.assertEqual(first['account_state'],'active')
        self.assertEqual(first['required_action'],'select_server')
        self.assertEqual(first['agreement_versions'],{'terms':'local-test-v1','privacy':'local-test-v1'})
        self.assertIsNone(first['active_match']);self.assertFalse(first['match_status_available'])
        results=[]
        def refresh():results.append(self.request('/v1/auth/refresh',{'refresh_token':first['refresh_token']}))
        threads=[threading.Thread(target=refresh) for _ in range(8)]
        for thread in threads:thread.start()
        for thread in threads:thread.join()
        self.assertEqual(sorted(code for code,_ in results),[200]+[401]*7)
        second=self.auth_login('9')
        request=Request(self.base+'/v1/auth/session',method='DELETE',headers={'Authorization':'Bearer '+first['token']})
        with urlopen(request) as response:self.assertEqual(response.status,200)
        self.assertEqual(self.request('/v1/auth/refresh',{'refresh_token':second['refresh_token']})[0],200)

    def test_auth_sensitive_data_not_logged(self):
        import io
        from contextlib import redirect_stdout,redirect_stderr
        output=io.StringIO()
        with redirect_stdout(output),redirect_stderr(output):
            first=self.auth_login('a')
            self.request('/v1/auth/refresh',{'refresh_token':first['refresh_token']})
            self.request('/v1/auth/mini-session',{'platform_code':'sensitive-platform-probe'})
            self.request('/v1/account/agreements',{'agreement_versions':{'terms':'sensitive-consent-probe'}},first['token'])
        for secret in [first['access_token'],first['refresh_token'],'sensitive-platform-probe','sensitive-consent-probe']:
            self.assertNotIn(secret,output.getvalue())

    def test_wechat_cannot_create_or_read_development_profile(self):
        from unittest.mock import patch
        config={'agreement_versions':{'terms':'release-1','privacy':'release-1'}}
        payload={'platform_code':'fixture-code','client_build':1,'agreement_versions':config['agreement_versions']}
        with patch('app.wechat_configuration',return_value=config),patch('app.wechat_exchange',return_value='wx-isolation-fixture'):
            session=self.request('/v1/auth/mini-session',payload)[1]['data']
        token=session['token'];account=session['account_id']
        reads=['/v1/profile/roles?world_id=development-main','/v1/profile/roles/unknown','/v1/tutorial']
        writes=['/v1/profile/roles','/character/context','/character/operation-status','/characters','/character/enter','/training/start','/tutorial/open','/tutorial/skip','/lobby/open','/lobby/prepare','/v1/tutorial/start','/v1/tutorial/progress','/v1/tutorial/skip']
        data={'world_id':'development-main','display_name':'正式玩家','base_avatar_id':'appearance_female_01'}
        for path in reads+writes:
            with self.subTest(path=path):
                status,response=self.request(path,None if path in reads else data,token)
                self.assertEqual(status,503)
                self.assertEqual(response.get('code',response.get('error')),'FORMAL_WORLD_UNAVAILABLE')
        self.assertFalse(any(key[0]==account for key in self.server.profiles))
        self.assertFalse(any(key[0]==account for key in self.server.roles))
        self.assertFalse(any(key[0]==account for key in self.server.mutations))
        self.request('/v1/auth/session',token=token,method='DELETE')
        self.assertEqual(self.request(reads[0],token=token)[0],401)
        self.assertEqual(self.request('/characters',data,token)[0],401)

    def test_formal_tutorial_lobby_match_chain(self):
        from unittest.mock import patch
        from app import FormalWorldStore
        import copy,uuid
        config={'agreement_versions':{'terms':'fixture','privacy':'fixture'}}
        with patch('app.wechat_configuration',return_value=config),patch('app.wechat_exchange',return_value='wx-chain'):
            login=self.request('/v1/auth/mini-session',dict(platform_code='fixture',client_build=1,agreement_versions=config['agreement_versions']))[1]['data']
        token=login['token'];account=login['account_id']
        with patch.dict(self.server.formal_world.servers,{'formal-1':'world-formal','formal-2':'world-formal'},clear=True):
            self.assertEqual(self.request('/v1/servers/enter',dict(server_id='formal-1',client_build=1),token)[0],200)
            with patch.dict(os.environ,{'CR_NICKNAME_RULES':'fixture-only'}),patch('app.nickname_allowed',return_value=True):
                role=self.request('/v1/profile/roles',dict(world_id='world-formal',display_name='正式流程',base_avatar_id='appearance_female_01'),token)[1]['data']['role']
            entry=self.request('/v1/sessions/enter',dict(server_id='formal-1',role_id=role['role_id'],client_build=1,manifest_version='local-bundled-v1',protocol_version='local-test-v0'),token)
            if self.server.room_bridge:
                self.assertEqual(entry[0],200);self.assertEqual(entry[1]['data']['entry_state'],'tutorial')
            else:self.assertEqual(entry[0],503) # Unknown active-match state must fail closed.
            scope=dict(server_id='formal-1',role_id=role['role_id'],tutorial_version='1.0',rules_version='fd07-v1')
            self.assertEqual(self.request('/tutorial/open',scope,token)[0],200)
            self.assertEqual(self.request('/training/open',{**scope,'server_id':'local-1','open_id':'bad'},token)[0],404)
            opened=self.request('/training/open',{**scope,'open_id':'one'},token)
            self.assertEqual(opened[0],200);self.assertEqual(opened[1]['stage_id'],'G01')
            snapshot=opened[1]
            save={**scope,'runtime_id':snapshot['runtime_id'],'mutation_id':'save-formal','expected_revision':snapshot['progress_revision'],'kind':'skipped'}
            original=self.server.formal_world.identity_profile(account,'formal-1')
            self.server.db.execute("CREATE TRIGGER reject_formal_training_receipt BEFORE INSERT ON fw_mutations BEGIN SELECT RAISE(ABORT,'fixture'); END")
            try:self.assertEqual(self.request('/training/save',save,token)[0],503)
            finally:self.server.db.execute('DROP TRIGGER reject_formal_training_receipt')
            self.assertEqual(self.server.formal_world.identity_profile(account,'formal-1'),original)
            self.assertEqual(self.request('/training/status',save,token)[1]['kind'],'not_received')
            snapshot=self.request('/training/open',{**scope,'open_id':'retry'},token)[1]
            save.update(runtime_id=snapshot['runtime_id'],expected_revision=snapshot['progress_revision'])
            self.assertEqual(self.request('/training/save',save,token)[0],200)
            # Reconstruct the central store and clear runtime receipts to model process-level reload.
            self.server.runtimes.clear();self.server.mutations.clear()
            self.server.formal_world=FormalWorldStore(self.server.db,dict(self.server.formal_world.servers))
            result=self.request('/training/status',save,token)
            self.assertEqual(result[1]['kind'],'committed');self.assertEqual(self.request('/training/save',save,token)[0],200)
            self.assertEqual(self.request('/v1/tutorial',token=token)[1]['data']['status'],'skipped')
            before=self.server.formal_world.profile(account,'formal-1')
            replay=self.request('/training/open',{**scope,'open_id':'replay','replay':True},token)[1]
            self.assertEqual(replay['stage_id'],'G01')
            self.assertEqual(self.server.formal_world.profile(account,'formal-1'),before)
            self.assertEqual(self.request('/v1/servers/enter',dict(server_id='formal-2',client_build=1),token)[0],200)
            lobby=self.request('/v1/lobby',token=token)
            self.assertEqual(lobby[0],200);self.assertEqual(lobby[1]['data']['scope'],'formal')
            self.assertEqual(lobby[1]['data']['profile']['player_id'],role['player_id'])
            self.assertEqual(lobby[1]['data']['wallet']['collection_coin'],'0')
            with patch.object(self.server.formal_world,'profile',side_effect=OSError('unavailable')):
                degraded=self.request('/v1/lobby',token=token)
            self.assertEqual(degraded[0],200);self.assertFalse(degraded[1]['data']['wallet_available']);self.assertIsNone(degraded[1]['data']['wallet'])
            self.assertEqual(self.request('/v1/profile/appearance',token=token)[1]['data']['slots']['outfit'],'local-initial')
            if self.server.room_bridge:
                self.assertEqual(self.request('/v1/match/tickets',dict(map_id='M001',content_version='local-bundled-v1',protocol_version='local-test-v0'),token)[1]['code'],'WORLD_CONTENT_UNAVAILABLE')
                from test_formal_world import era_config
                self.server.formal_world.configure_eras('world-formal',era_config())
                ticket=self.request('/v1/match/tickets',dict(map_id='M001',content_version='local-bundled-v1',protocol_version='local-test-v0'),token)
                self.assertEqual(ticket[0],200,ticket)
                current=self.request('/v1/match/current',token=token)[1]['data'];self.assertEqual(current['ticket_id'],ticket[1]['data']['ticket_id'])
                enter=self.request('/v1/sessions/enter',dict(server_id='formal-2',role_id=role['role_id'],client_build=1,manifest_version='local-bundled-v1',protocol_version='local-test-v0'),token)
                self.assertEqual(enter[1]['data']['entry_state'],'reconnect')
                self.request('/v1/match/tickets/'+current['ticket_id'],token=token,method='DELETE')
            self.assertFalse(any(k[0]==account for k in self.server.roles));self.assertFalse(any(k[0]==account for k in self.server.profiles))
            self.assertEqual(self.server.db.execute('SELECT count(*) FROM fw_wallet_entries WHERE player=?',(role['player_id'],)).fetchone()[0],0)
            self.assertEqual(self.server.db.execute('SELECT count(*) FROM fw_eligibility WHERE account=?',(account,)).fetchone()[0],0)

    def test_wechat_first_formal_role_flow(self):
        from unittest.mock import patch
        from pathlib import Path
        config={'agreement_versions':{'terms':'release-1','privacy':'release-1'}}
        payload={'platform_code':'fixture-code','client_build':1,'agreement_versions':config['agreement_versions']}
        with patch('app.wechat_configuration',return_value=config),patch('app.wechat_exchange',return_value='wx-formal-first'):
            token=self.request('/v1/auth/mini-session',payload)[1]['data']['token']
        directory={'formal-first':'formal-first-world','formal-alternate':'formal-first-world'}
        with patch.dict(self.server.formal_world.servers,directory,clear=True),tempfile.TemporaryDirectory() as folder:
            rules=Path(folder)/'names.json';rules.write_text(json.dumps({'version':'fixture','blocked_exact':['禁止名称'],'blocked_contains':[]}),encoding='utf-8')
            listing=self.request('/v1/servers',token=token)
            self.assertEqual(listing[0],200)
            self.assertEqual({x['server_id'] for x in listing[1]['data']['servers']},set(directory))
            self.assertEqual(self.request('/v1/servers/enter',{'server_id':'local-1','client_build':1},token)[0],404)
            self.assertEqual(self.request('/v1/servers/enter',{'server_id':'formal-first','client_build':1},token)[0],200)
            path='/v1/profile/roles';query=path+'?world_id=formal-first-world'
            self.assertEqual(self.request(query,token=token)[1]['data']['roles'],[])
            body={'world_id':'formal-first-world','display_name':'  Ａ正式  ','base_avatar_id':'appearance_female_01'}
            with patch.dict(os.environ,{'CR_NICKNAME_RULES':''}):self.assertEqual(self.request(path,body,token)[1]['code'],'NAME_REVIEW_UNAVAILABLE')
            with patch.dict(os.environ,{'CR_NICKNAME_RULES':str(rules)}):
                self.assertEqual(self.request(path,{**body,'world_id':'development-main'},token)[0],404)
                self.assertEqual(self.request(path,{**body,'base_avatar_id':'unowned'},token)[0],400)
                self.assertEqual(self.request(path,{**body,'display_name':'禁止名称'},token)[1]['code'],'NAME_REJECTED')
                import app
                catalog=app.server_catalog()
                with patch('app.server_catalog',return_value={**catalog,'status':'maintenance'}):self.assertEqual(self.request(path,body,token)[1]['code'],'SERVER_UNAVAILABLE')
                results=[]
                threads=[threading.Thread(target=lambda:results.append(self.request(path,body,token))) for _ in range(4)]
                for t in threads:t.start()
                for t in threads:t.join()
                self.assertEqual([r[0] for r in results],[200]*4)
                roles=[r[1]['data']['role'] for r in results]
                self.assertEqual(len({r['role_id'] for r in roles}),1)
                self.assertEqual(sum(r[1]['data']['kind']=='created' for r in results),1)
                role=roles[0];self.assertEqual(role['display_name'],'A正式')
                self.assertEqual(role['fd07_tutorial']['status'],'not_started')
                self.assertEqual(self.request(query,token=token)[1]['data']['roles'],[role])
                self.assertEqual(self.request(path+'/'+role['role_id'],token=token)[0],200)
                self.assertEqual(self.request(path+'/other',token=token)[0],404)
                with patch('app.wechat_configuration',return_value=config),patch('app.wechat_exchange',return_value='wx-formal-other'):
                    other=self.request('/v1/auth/mini-session',payload)[1]['data']['token']
                self.assertEqual(self.request('/v1/servers/enter',{'server_id':'formal-first','client_build':1},other)[0],200)
                self.assertEqual(self.request(path+'/'+role['role_id'],token=other)[0],404)

                self.assertEqual(self.request('/v1/servers/enter',{'server_id':'formal-alternate','client_build':1},token)[0],200)
                self.assertEqual(self.request(path,body,token)[1]['data']['role'],role)
                self.assertEqual(self.server.formal_world.profile('wx-formal-first','formal-first')['collection_coin_balance'],'0')
                self.assertNotIn(('wx-formal-first','development-main'),self.server.profiles)

    def test_wechat_configured_session_contract(self):
        from unittest.mock import patch
        from wechat_auth import AuthError
        config={'agreement_versions':{'terms':'release-1','privacy':'release-1'}}
        payload={'platform_code':'fixture-code','client_build':1,'agreement_versions':config['agreement_versions']}
        with patch('app.wechat_configuration',return_value=config),patch('app.wechat_exchange',return_value='wx-fixture-account') as exchange:
            self.assertEqual(self.request('/v1/auth/mini-session',{**payload,'agreement_versions':{}})[0],409);exchange.assert_not_called()
            first=self.request('/v1/auth/mini-session',payload)[1]['data']
            self.assertEqual(first['mode'],'wechat-mini');self.assertEqual(first['expires_in'],900)
            self.assertEqual(first['agreement_versions'],config['agreement_versions'])
            second=self.request('/v1/auth/mini-session',payload)[1]['data']
            self.assertEqual(second['account_id'],first['account_id'])
            self.assertEqual(self.request('/v1/auth/refresh',{'refresh_token':first['refresh_token']})[1]['code'],'SESSION_REPLACED')
            refreshed=self.request('/v1/auth/refresh',{'refresh_token':second['refresh_token']})[1]['data']
            self.assertEqual(refreshed['mode'],'wechat-mini')
            self.assertEqual(self.request('/v1/account/agreements',{'agreement_versions':config['agreement_versions']},refreshed['token'])[0],200)
            exchange.side_effect=AuthError('PLATFORM_CODE_INVALID',401)
            self.assertEqual(self.request('/v1/auth/mini-session',payload)[0],401)

    def test_content_manifest_distribution(self):
        from unittest.mock import patch
        path='/v1/content/manifest?version=qa-v1'
        with patch.dict(os.environ,{'CR_CONTENT_MANIFEST_DIR':''}):
            self.assertEqual(self.request(path)[1]['code'],'CONTENT_NOT_READY')
        for invalid in ('', '?version=..','?version=../../secret','?version=x&version=y','?version=x&extra=y'):
            self.assertEqual(self.request('/v1/content/manifest'+invalid)[0],400)
        with tempfile.TemporaryDirectory() as directory, patch.dict(os.environ,{'CR_CONTENT_MANIFEST_DIR':directory}):
            self.assertEqual(self.request(path)[0],404)
            file=os.path.join(directory,'qa-v1.json')
            # Distribution fixture is not a trusted or deployable signed release.
            data={'manifest_version':'qa-v1','signature':{'algorithm':'RSA-SHA256-PKCS1','key_id':'qa','value':'untrusted-fixture'},'resources':[]}
            with open(file,'w') as f:json.dump(data,f)
            status,reply=self.request(path)
            self.assertEqual(status,200);self.assertEqual(reply['data'],data);self.assertTrue(reply['server_time']);self.assertTrue(reply['request_id'])
            for invalid in ('{broken',json.dumps({**data,'manifest_version':'different'}),json.dumps({**data,'signature':{}}),' '* (4*1024*1024+1)):
                with open(file,'w') as f:f.write(invalid)
                self.assertEqual(self.request(path)[1]['code'],'CONTENT_MANIFEST_INVALID')

    def test_wechat_bootstrap_policy_and_channel_isolation(self):
        from unittest.mock import patch
        from app import bootstrap_config
        from wechat_auth import AuthError
        path='/v1/bootstrap?platform=wechat-minigame&channel=wechat&client_build=1&protocol_version=local-test-v0&locale=zh-CN'
        with patch('app.wechat_public_policies',side_effect=AuthError('PLATFORM_AUTH_UNAVAILABLE')):
            self.assertEqual(self.request(path)[1]['code'],'PLATFORM_AUTH_UNAVAILABLE')
        policy={'agreement_versions':{'terms':'approved-fixture','privacy':'approved-fixture'}}
        with patch('app.wechat_public_policies',return_value=policy):
            self.assertEqual(self.request(path)[1]['code'],'CONTENT_MANIFEST_UNAVAILABLE')
            config=bootstrap_config();config['manifest_version']='signed-fixture'
            with patch('app.bootstrap_config',return_value=config):
                status,response=self.request(path);self.assertEqual(status,200)
                flags=response['data']['feature_flags'];self.assertTrue(flags['supported_environment'])
                self.assertFalse(flags['development_environment']);self.assertFalse(flags['bundled_resources_allowed'])
                self.assertEqual(response['data']['required_agreements'][0]['version'],'approved-fixture')
                for key,value in [('platform=wechat-minigame','platform=tuanjie-editor'),('protocol_version=local-test-v0','protocol_version=unknown')]:
                    self.assertFalse(self.request(path.replace(key,value))[1]['data']['feature_flags']['supported_environment'])
                policy['agreement_versions']['terms']='local-test-v1'
                self.assertEqual(self.request(path)[1]['code'],'PLATFORM_AUTH_CONFIG_INVALID')

    def test_bootstrap_contract(self):
        path='/v1/bootstrap?platform=tuanjie-editor&channel=development&client_build=1&protocol_version=local-test-v0&locale=zh-CN'
        status,result=self.request(path)
        self.assertEqual(status,200)
        self.assertEqual(result['server_time'],result['data']['server_time'])
        self.assertTrue(result['request_id'])
        data=result['data']
        self.assertFalse(data['maintenance']['enabled'])
        self.assertTrue(data['feature_flags']['supported_environment'])
        self.assertFalse(data['feature_flags']['matching_available'])
        self.assertEqual(data['manifest_version'],'local-bundled-v1')
        self.assertEqual(len(data['required_agreements']),2)
        for change in ('client_build=0','client_build=-1','client_build=1.0','client_build=2147483648'):
            self.assertEqual(self.request(path.replace('client_build=1',change))[0],400)
        for invalid in ('/v1/bootstrap',path+'&client_build=2',path+'&other=x',path.replace('locale=zh-CN','locale=')):
            self.assertEqual(self.request(invalid)[1]['code'],'INVALID_ARGUMENT')
        self.assertFalse(self.request(path.replace('local-test-v0','unknown'))[1]['data']['feature_flags']['supported_environment'])

    def test_match_admission_rechecks_maintenance(self):
        from unittest.mock import patch, Mock
        token=self.auth_login('f')['token']
        with tempfile.TemporaryDirectory() as directory:
            config=os.path.join(directory,'bootstrap.json')
            bridge=Mock()
            with patch.dict(os.environ,{'CR_BOOTSTRAP_CONFIG':config}), patch.object(self.server,'room_bridge',bridge):
                for body,code in ((json.dumps({'maintenance':{'enabled':True,'message':'maintenance','estimated_end_at':''}}),'SERVER_MAINTENANCE'),('{broken','BOOTSTRAP_UNAVAILABLE')):
                    with open(config,'w',encoding='utf-8') as f:f.write(body)
                    for path in ('/v1/match/tickets','/v1/matches/11111111-1111-1111-1111-111111111111/ready'):
                        status,result=self.request(path,{},token)
                        self.assertEqual(status,503)
                        self.assertEqual(result['code'],code)
                bridge.call.assert_not_called()

    def test_signed_content_pool_and_existing_ready(self):
        from unittest.mock import patch, Mock
        token=self.auth_login('8')['token']
        context=self.request('/character/context',{'server_id':'local-1'},token)[1]
        created=self.request('/characters',{'server_id':'local-1','session_handle':context['session_handle'],'mutation_id':'signed-role','appearance_id':'appearance_male_01','normalized_name':'资源验证'},token)
        self.assertEqual(created[0],200)
        self.request('/v1/tutorial/skip',{'tutorial_version':'fd07-v1'},token)
        with tempfile.TemporaryDirectory() as directory:
            config=os.path.join(directory,'bootstrap.json')
            with open(config,'w') as f:json.dump({'manifest_version':'signed-v1'},f)
            manifest={'manifest_version':'signed-v1','content_version':'assets-v1','rules_version':'fd1-baseline-1','protocol_version':'local-test-v0','resources':[{'group':'map:M001','required':True}]}
            with open(os.path.join(directory,'signed-v1.json'),'w') as f:json.dump(manifest,f)
            bridge=Mock();bridge.call.return_value={}
            with patch.dict(os.environ,{'CR_BOOTSTRAP_CONFIG':config,'CR_CONTENT_MANIFEST_DIR':directory}),patch.object(self.server,'room_bridge',bridge):
                payload={'map_id':'M001','content_version':'assets-v1','protocol_version':'local-test-v0'}
                self.assertEqual(self.request('/v1/match/tickets',payload,token)[0],200)
                self.assertEqual(bridge.call.call_args.kwargs['pool']['contentVersion'],'assets-v1')
                with open(config,'w') as f:json.dump({'manifest_version':'signed-v2'},f)
                self.assertEqual(self.request('/v1/match/tickets',payload,token)[1]['code'],'CONTENT_NOT_READY')
                ready={**payload,'rules_version':'fd1-baseline-1','map_version':'map-v1','gameplay_version':'game-v1'}
                self.assertEqual(self.request('/v1/matches/11111111-1111-1111-1111-111111111111/ready',ready,token)[0],200)
                self.assertEqual(bridge.call.call_args.kwargs['versions']['contentVersion'],'assets-v1')
                bridge.call.return_value={'active':{'status':'started','world_id':'development-main','alive':True,'content_version':'assets-v1','protocol_version':'local-test-v0','rules_version':'fd1-baseline-1'},'recovery':None}
                entry={'server_id':'local-1','role_id':created[1]['role']['role_id'],'client_build':1,'manifest_version':'signed-v1','protocol_version':'local-test-v0'}
                self.assertEqual(self.request('/v1/sessions/enter',entry,token)[1]['data']['entry_state'],'reconnect')
                bridge.call.return_value={'active':None,'recovery':None}
                expired=self.request('/v1/sessions/enter',entry,token)[1]['data']
                self.assertEqual(expired['entry_state'],'update_required')
                self.assertTrue(expired['previous_match_absent'])

    def test_bootstrap_configuration_and_maintenance_enforcement(self):
        from unittest.mock import patch
        path='/v1/bootstrap?platform=tuanjie-editor&channel=development&client_build=1&protocol_version=local-test-v0&locale=zh-CN'
        with tempfile.TemporaryDirectory() as directory:
            config=os.path.join(directory,'bootstrap.json')
            with patch.dict(os.environ,{'CR_BOOTSTRAP_CONFIG':config}):
                self.assertEqual(self.request(path)[1]['code'],'BOOTSTRAP_UNAVAILABLE')
                with open(config,'w',encoding='utf-8') as f:json.dump({'maintenance':{'enabled':True,'message':'测试维护','estimated_end_at':''},'min_client_build':2,'recommended_client_build':3},f)
                data=self.request(path)[1]['data'];self.assertTrue(data['maintenance']['enabled']);self.assertEqual(data['min_client_build'],2)
                for route in ('/dev/login','/characters','/character/enter','/lobby/prepare'):
                    self.assertEqual(self.request(route,{})[1]['error'],'SERVER_MAINTENANCE')
                for bad in ({'min_client_build':True},{'min_client_build':2},{'maintenance':{}},{'bundled_resources_allowed':'yes'},{'unknown':True}):
                    with open(config,'w') as f:json.dump(bad,f)
                    self.assertEqual(self.request(path)[0],503)
                    self.assertEqual(self.request('/dev/login',{})[1]['error'],'BOOTSTRAP_UNAVAILABLE')
                with open(config,'w') as f:f.write('{broken')
                self.assertEqual(self.request(path)[0],503)

    def test_lobby_services(self):
        from unittest.mock import patch
        from app import valid_campaign
        import copy
        _,login=self.request('/dev/login',{'acknowledge_test_mode':True,'policy_version':'local-test-v1'});token=login['token']
        _,context=self.request('/character/context',{'server_id':'local-1'},token)
        _,created=self.request('/characters',{'server_id':'local-1','session_handle':context['session_handle'],'mutation_id':'lobby-role','appearance_id':'appearance_female_01','normalized_name':'大厅验证'},token)
        scope={'server_id':'local-1','role_id':created['role']['role_id'],'page_instance_id':'page','request_id':'request'}
        for path in ('/lobby/prepare','/lobby/campaign','/lobby/ranking'):
            self.assertEqual(self.request(path,scope)[0],401)
            self.assertEqual(self.request(path,scope,token)[0],409)
        self.assertEqual(self.request('/tutorial/skip',{**scope,'mutation_id':'lobby-skip','expected_revision':0},token)[0],200)
        before=copy.deepcopy((self.server.roles,self.server.mutations))
        for path in ('/lobby/prepare','/lobby/campaign','/lobby/ranking'):
            self.assertEqual(self.request(path,{**scope,'role_id':'other'},token)[0],404)
            self.assertEqual(self.request(path,{**scope,'request_id':''},token)[0],400)
        code,reply=self.request('/lobby/prepare',scope,token)
        self.assertEqual(code,200);self.assertEqual(reply['kind'],'blocked')
        for key,value in scope.items():self.assertEqual(reply[key],value)
        fixture={'campaign_id':'qa-only','scope':'global','revision':1,'current':0,'target':100,'release_state':'collecting','next_zone_name':'测试区域','as_of':'test','stages':[{'zone_id':'qa','title':'测试区域','state':'collecting','category':'fiction'}]}
        self.assertTrue(valid_campaign(fixture))
        for change in ({'current':True},{'target':0},{'current':-1},{'release_state':'published'},{'scope':'player'},{'stages':[]}):self.assertFalse(valid_campaign({**fixture,**change}))
        with tempfile.TemporaryDirectory() as directory:
            path=os.path.join(directory,'campaign.json')
            with patch.dict(os.environ,{'CR_CAMPAIGN_SNAPSHOT':path}):
                self.assertEqual(self.request('/lobby/campaign',scope,token)[1]['kind'],'unavailable')
                with open(path,'w',encoding='utf-8') as f:json.dump(fixture,f)
                self.assertEqual(self.request('/lobby/campaign',scope,token)[1]['campaign'],fixture)
                self.assertTrue(valid_campaign({**fixture,'current':100,'release_state':'preparing'}))
                self.assertTrue(valid_campaign({**fixture,'current':100,'release_state':'published','published_revision':1}))
                with open(path,'w') as f:f.write('{invalid')
                self.assertEqual(self.request('/lobby/campaign',scope,token)[1]['kind'],'unavailable')
        with tempfile.TemporaryDirectory() as directory:
            path=os.path.join(directory,'rank.json')
            with patch.dict(os.environ,{'CR_RANKING_SNAPSHOT':path}):
                self.assertEqual(self.request('/lobby/ranking',scope,token)[1]['kind'],'unavailable')
                board={'rank_board_id':'qa-board','season_id':'qa-season','scope':'global','revision':1,'as_of':'test','rows':[{'role_id':'peer-'+str(i),'name':'测试玩家'+str(i),'rank':i+1,'score':100} for i in range(3)]+[{'role_id':scope['role_id'],'name':'本人','rank':4,'score':10}]}
                with open(path,'w',encoding='utf-8') as f:json.dump(board,f)
                reply=self.request('/lobby/ranking',{**scope,'self':{'score':999999}},token)[1]
                self.assertEqual(reply['ranking']['rows'],board['rows'][:3]);self.assertEqual(reply['ranking']['self'],board['rows'][3]);self.assertEqual(reply['request_id'],scope['request_id'])
                board.update(season_id='new-season',revision=0,rows=[])
                with open(path,'w',encoding='utf-8') as f:json.dump(board,f)
                result=self.request('/lobby/ranking',scope,token)[1]['ranking'];self.assertEqual(result['rows'],[]);self.assertIsNone(result['self']);self.assertEqual(result['season_id'],'new-season')
                with open(path,'w') as f:f.write('{invalid')
                self.assertEqual(self.request('/lobby/ranking',scope,token)[1]['kind'],'unavailable')
        self.assertEqual(before,(self.server.roles,self.server.mutations))

    def test_ranking_validation(self):
        from app import ranking_preview
        value={'rank_board_id':'board','season_id':'season','scope':'global','revision':0,'as_of':'test','rows':[{'role_id':'a','name':'甲','rank':1,'score':100},{'role_id':'b','name':'乙','rank':1,'score':100}]}
        self.assertEqual(ranking_preview(value,'a')['rows'],value['rows'])
        self.assertIsNone(ranking_preview(value,'absent')['self'])
        for change in ({'scope':'local'},{'revision':True},{'rows':None},{'rows':[value['rows'][0]]*2}):self.assertIsNone(ranking_preview({**value,**change},'a'))
        for change in ({'rank':0},{'score':-1},{'score':float('nan')},{'score':True},{'rank':9007199254740992}):self.assertIsNone(ranking_preview({**value,'rows':[{**value['rows'][0],**change}]},'a'))
        self.assertIsNone(ranking_preview({**value,'rows':[{**value['rows'][0],'rank':2},value['rows'][1]]},'a'))
    @classmethod
    def setUpClass(cls):
        cls.server=LocalServer(('127.0.0.1',0))
        cls.thread=threading.Thread(target=cls.server.serve_forever,daemon=True)
        cls.thread.start()
        cls.base='http://127.0.0.1:'+str(cls.server.server_port)
    @classmethod
    def tearDownClass(cls):
        cls.server.shutdown();cls.server.server_close();cls.thread.join()
    def request(self,path,data=None,token=None,method=None,headers=None):
        request=Request(self.base+path,headers=headers or {},data=json.dumps(data).encode() if data is not None else None,method=method)
        if token:request.add_header('Authorization','Bearer '+token)
        try:
            with urlopen(request,timeout=2) as response:return response.status,json.load(response)
        except HTTPError as e:return e.code,json.load(e)
    def test_wishes_private_quota_and_no_reward(self):
        token=self.auth_login('c')['token']
        before=list(self.server.db.execute('SELECT * FROM development_wallets'))
        payload={'text':'给我金币','category':'experience'};headers={'Idempotency-Key':'1'*32}
        self.assertEqual(self.request('/v1/wishes',payload,headers=headers)[0],401)
        first=self.request('/v1/wishes',payload,token,headers=headers)
        self.assertEqual(first[0],200);self.assertEqual(first[1]['data']['remaining_today'],2)
        self.assertEqual(self.request('/v1/wishes',payload,token,headers=headers)[1]['data'],first[1]['data'])
        for i in (2,3):self.assertEqual(self.request('/v1/wishes',payload,token,headers={'Idempotency-Key':str(i)*32})[0],200)
        self.assertEqual(self.request('/v1/wishes',payload,token,headers={'Idempotency-Key':'4'*32})[0],429)
        self.assertEqual(self.request('/v1/wishes',{**payload,'match_id':'other-match'},token,headers=headers)[0],400)
        self.assertEqual(list(self.server.db.execute('SELECT * FROM development_wallets')),before)

    def test_deletion_policy_http_and_private_inbox(self):
        from unittest.mock import patch
        from pathlib import Path
        token=self.auth_login('c')['token']
        with patch.dict(os.environ,{'CR_ACCOUNT_DELETION_POLICY':''}):
            self.assertFalse(self.request('/v1/account/deletion-request',token=token)[1]['data']['available'])
            self.assertEqual(self.request('/v1/account/deletion-request',{'policy_version':'missing','confirmed':True},token)[0],503)
        with tempfile.TemporaryDirectory() as td:
            p=Path(td)/'policy';p.write_text(json.dumps(dict(version='fixture-v1',privacy_body='测试隐私正文',deletion_scope='测试范围',retention_notice='测试保留',cooldown_seconds=60,withdrawal_seconds=30)),encoding='utf-8')
            with patch.dict(os.environ,{'CR_ACCOUNT_DELETION_POLICY':str(p)}):
                v=self.request('/v1/account/deletion-request',token=token)[1]['data']
                self.assertEqual(self.request('/policies')[1]['privacy'],v['policy']['privacy_text'])
                self.assertEqual(self.request('/v1/account/deletion-request',{'policy_version':'old','confirmed':True},token)[0],409)
                result=self.request('/v1/account/deletion-request',{'policy_version':'fixture-v1','confirmed':True},token)[1]['data']
                self.assertEqual(result['request']['status'],'requested')
                self.assertEqual(self.request('/v1/account/deletion-request',{},token,method='DELETE')[1]['data']['request']['status'],'cancelled')
        context=self.request('/character/context',{'server_id':'local-1'},token)[1]
        self.assertEqual(self.request('/characters',{'server_id':'local-1','session_handle':context['session_handle'],'mutation_id':'fd24-role','appearance_id':'appearance_male_01','normalized_name':'通知测试'},token)[0],200)
        self.assertEqual(self.request('/v1/notifications?scope=account',token=token)[1]['data']['items'],[])
        account=self.server.accounts[token]
        with self.server.db:self.server.account_notifications.put(account,'','fixture','feedback_resolved','处理结果','已收到')
        notice=self.request('/v1/notifications?scope=account',token=token)[1]['data']['items'][0]
        for _ in range(2):self.assertEqual(self.request('/v1/notifications/'+notice['notification_id']+'/read',{},token)[0],200)
        self.assertEqual(self.request('/v1/notifications?scope=account',token=token)[1]['data']['unread_count'],0)
        self.assertEqual(self.request('/v1/account/deletion-request')[0],401)
        self.assertEqual(self.request('/v1/account/deletion-request?account=other',token=token)[0],400)

    def test_login_and_expiry(self):
        self.assertEqual(self.request('/servers')[0],401)
        self.assertEqual(self.request('/dev/login',{})[0],400)
        code,data=self.request('/dev/login',{'acknowledge_test_mode':True,'policy_version':'local-test-v1'})
        self.assertEqual(code,200)
        self.assertEqual(self.request('/dev/login',{'acknowledge_test_mode':True,'policy_version':'old'})[0],409)
        token=data['token']
        self.assertEqual(self.request('/servers',token=token)[1]['servers'][0]['id'],'local-1')
        with self.server.lock:self.server.sessions[token]=0
        self.assertEqual(self.request('/servers',token=token)[0],401)
    def test_input_confirmation_api_validation_and_retry(self):
        _,login=self.request('/dev/login',{'acknowledge_test_mode':True,'policy_version':'local-test-v1'});token=login['token']
        _,context=self.request('/character/context',{'server_id':'local-1'},token)
        _,created=self.request('/characters',{'server_id':'local-1','session_handle':context['session_handle'],'mutation_id':'motion-role','appearance_id':'appearance_male_01','normalized_name':'移动验证'},token)
        scope={'server_id':'local-1','role_id':created['role']['role_id'],'tutorial_version':'1.0'}
        clock=self.server.clock
        try:
            self.server.clock=lambda:100.
            _,state=self.request('/training/open',{**scope,'open_id':'motion'},token)
            self.assertEqual(state['motion_version'],2)
            action={**scope,'runtime_id':state['runtime_id'],'motion_version':2,'seq':1,'command':'resume','inputs':[]}
            self.assertEqual(self.request('/training/action',action,token)[0],200)
            self.server.clock=lambda:100.1
            action.update(seq=2,command='move',inputs=[{'seq':i+1,'x':1,'y':0} for i in range(6)])
            code,result=self.request('/training/action',action,token)
            self.assertEqual(code,200);self.assertEqual(result['input_ack'],6);self.assertAlmostEqual(result['x'],426)
            self.assertEqual(self.request('/training/action',action,token)[1],result)
            invalid={**action,'seq':3}
            self.assertEqual(self.request('/training/action',invalid,token)[0],400)
            for frames in ([{'seq':7,'x':float('nan'),'y':0}],[{'seq':7,'x':True,'y':0}],[{'seq':i+7,'x':1,'y':0} for i in range(31)]):
                self.assertEqual(self.request('/training/action',{**invalid,'inputs':frames},token)[0],400)
            self.assertEqual(self.request('/training/action',{**invalid,'inputs':[]},token)[1]['input_ack'],6)
        finally:self.server.clock=clock

    def test_policy_is_not_production(self):
        self.assertFalse(self.request('/policies')[1]['allow_publish'])
        self.assertEqual(self.request('/unknown')[0],404)
    def test_character_create_is_authoritative_and_idempotent(self):
        _,login=self.request('/dev/login',{'acknowledge_test_mode':True,'policy_version':'local-test-v1'});token=login['token']
        code,context=self.request('/character/context',{'server_id':'local-1'},token);self.assertEqual(code,200);self.assertTrue(context['can_create'])
        request={'server_id':'local-1','session_handle':context['session_handle'],'context_version':context['context_version'],'mutation_id':'create-1','appearance_id':'appearance_female_01','normalized_name':'测试者'}
        code,created=self.request('/characters',request,token);self.assertEqual(code,200);self.assertEqual(created['kind'],'created')
        self.assertEqual(self.request('/characters',request,token)[1],created)
        self.assertEqual(self.request('/characters',{**request,'mutation_id':'create-2','normalized_name':'另一个'},token)[1]['error']['code'],'ROLE_LIMIT')
        enter={'server_id':'local-1','session_handle':context['session_handle'],'mutation_id':'enter-1','role_id':created['role']['role_id']}
        self.assertEqual(self.request('/character/enter',enter,token)[1]['entry']['destination'],'tutorial')
    def test_skip_lobby_and_status(self):
        _,login=self.request('/dev/login',{'acknowledge_test_mode':True,'policy_version':'local-test-v1'});token=login['token']
        _,context=self.request('/character/context',{'server_id':'local-1'},token)
        _,created=self.request('/characters',{'server_id':'local-1','session_handle':context['session_handle'],'mutation_id':'skip-role','appearance_id':'appearance_male_01','normalized_name':'测试路由'},token)
        scope={'server_id':'local-1','role_id':created['role']['role_id']}
        self.assertEqual(self.request('/tutorial/open',scope)[0],401)
        self.assertEqual(self.request('/tutorial/open',{**scope,'role_id':'other'},token)[0],404)
        self.assertEqual(self.request('/lobby/open',scope,token)[0],409)
        self.assertEqual(self.request('/tutorial/status',{**scope,'mutation_id':'skip'},token)[1]['kind'],'not_received')
        request={**scope,'mutation_id':'skip','expected_revision':0}
        _,receipt=self.request('/tutorial/skip',request,token)
        self.assertEqual(receipt['completion_kind'],'skipped')
        self.assertEqual(self.request('/tutorial/skip',request,token)[1],receipt)
        self.assertEqual(self.request('/tutorial/skip',{**request,'expected_revision':1},token)[0],409)
        self.assertEqual(self.request('/tutorial/status',{**scope,'mutation_id':'skip'},token)[1]['result'],receipt)
        code,lobby=self.request('/lobby/open',scope,token);self.assertEqual(code,200);self.assertFalse(lobby['matching_available'])
        self.assertEqual(lobby['role']['appearance_id'],'appearance_male_01')
        self.assertEqual({f['module'] for f in lobby['features']},{'character_outfit','inventory','civilization_codex','notice','settings','global_composite_rank'})
        self.assertTrue(all(f['enabled']==(f['module']=='global_composite_rank') and f['reason'] for f in lobby['features']))
        self.assertEqual(self.request('/lobby/open',{**scope,'features':[{'module':'inventory','enabled':True}]},token)[1]['features'],lobby['features'])
        _,entry=self.request('/character/enter',{**scope,'session_handle':context['session_handle'],'mutation_id':'after-skip'},token)
        self.assertEqual(entry['entry']['destination'],'lobby')
        with self.server.lock:self.server.roles[(login['account_id'],'local-1')][0]['onboarding_completion_kind']='finished'
        self.assertEqual(self.request('/tutorial/skip',{**scope,'mutation_id':'later','expected_revision':1},token)[1]['completion_kind'],'finished')
    def test_training_authority_idempotency_and_checkpoint(self):
        _,login=self.request('/dev/login',{'acknowledge_test_mode':True,'policy_version':'local-test-v1','resume_key':'a'*64});token=login['token']
        _,context=self.request('/character/context',{'server_id':'local-1'},token)
        _,created=self.request('/characters',{'server_id':'local-1','session_handle':context['session_handle'],'mutation_id':'training-role','appearance_id':'appearance_male_01','normalized_name':'教学验证'},token)
        scope={'server_id':'local-1','role_id':created['role']['role_id'],'tutorial_version':'1.0'}
        code,state=self.request('/training/open',{**scope,'open_id':'one'},token);self.assertEqual(code,200)
        self.assertEqual(self.request('/training/open',{**scope,'open_id':'one'},token)[1]['runtime_id'],state['runtime_id'])
        self.assertEqual(self.request('/training/open',{**scope,'open_id':'x','tutorial_version':'unknown'},token)[0],409)
        base={**scope,'runtime_id':state['runtime_id']}
        action={**base,'seq':1,'command':'move','x':1000000,'health':100,'complete':True}
        code,paused=self.request('/training/action',action,token);self.assertEqual(code,200);self.assertEqual(paused['x'],400);self.assertFalse(paused['complete'])
        self.assertEqual(self.request('/training/action',action,token)[1],paused)
        self.assertEqual(self.request('/training/action',{**action,'x':0},token)[0],409)
        save={**base,'mutation_id':'training-save','expected_revision':0,'kind':'finished'}
        self.assertEqual(self.request('/training/save',save,token)[0],409)
        with self.server.lock:self.server.roles[(login['account_id'],'local-1')][0]['can_skip']=False
        self.assertEqual(self.request('/training/save',{**save,'kind':'skipped'},token)[0],409)
        with self.server.lock:self.server.roles[(login['account_id'],'local-1')][0]['can_skip']=True
        save['kind']='skipped';code,result=self.request('/training/save',save,token);self.assertEqual(code,200)
        self.assertEqual(result['learned_steps'],[]);self.assertEqual(result['completion_kind'],'skipped')
        self.assertEqual(self.request('/training/save',save,token)[1],result)
        self.assertEqual(self.request('/training/status',save,token)[1]['result'],result)
        self.assertEqual(self.request('/training/save',{**save,'kind':'checkpoint'},token)[0],409)
        _,again=self.request('/dev/login',{'acknowledge_test_mode':True,'policy_version':'local-test-v1','resume_key':'a'*64})
        self.assertNotEqual(token,again['token']);self.assertEqual(login['account_id'],again['account_id'])
        self.assertEqual(self.request('/training/status',save,again['token'])[1]['kind'],'committed')
        self.assertEqual(self.request('/training/status',save,token)[0],401)
        token=again['token']
        self.assertEqual(self.request('/training/status',{**save,'role_id':'wrong'},token)[0],404)
        # Replay completion upgrades skipped; later skip cannot downgrade finished.
        _,practice=self.request('/training/open',{**scope,'open_id':'replay','replay':True},token)
        with self.server.lock:
            runtime=self.server.runtimes[(login['account_id'],'local-1',scope['role_id'])][1]
            runtime.complete=True;runtime.learned=[1,2,3,4,5,6];runtime.step=6
        finished={**scope,'runtime_id':practice['runtime_id'],'mutation_id':'finished','expected_revision':1,'kind':'finished'}
        self.assertEqual(self.request('/training/save',finished,token)[1]['completion_kind'],'finished')
        later={**finished,'mutation_id':'later-skip','expected_revision':2,'kind':'skipped'}
        self.assertEqual(self.request('/training/save',later,token)[1]['completion_kind'],'finished')
        _,practice=self.request('/training/open',{**scope,'open_id':'failure-test'},token)
        failing={**scope,'runtime_id':practice['runtime_id'],'mutation_id':'disk-failure','expected_revision':3,'kind':'checkpoint'}
        persist=self.server.persist
        def fail():raise OSError('test disk unavailable')
        self.server.persist=fail
        try:self.assertEqual(self.request('/training/save',failing,token)[0],503)
        finally:self.server.persist=persist
        self.assertEqual(self.request('/training/status',failing,token)[1]['kind'],'not_received')

class SimulationTests(unittest.TestCase):
    def test_fixed_inputs_budget_stop_reverse_and_transition(self):
        s=self.sim()
        frames=lambda start,count,x:[{'seq':n,'x':x,'y':0} for n in range(start,start+count)]
        s.fixed_action(.1,'move',frames(1,30,1000))
        self.assertEqual(s.input_ack,6);self.assertAlmostEqual(s.x,426)
        s.fixed_action(.1,'move',frames(7,24,1))
        self.assertEqual(s.input_ack,6);self.assertAlmostEqual(s.x,426)
        s.fixed_action(.2,'move',frames(7,6,0));self.assertAlmostEqual(s.x,426)
        s.fixed_action(.3,'move',frames(13,6,-1));self.assertAlmostEqual(s.x,400)
        s.fixed_action(.4,'pause',frames(19,6,1));self.assertEqual(s.input_ack,18)
        s.fixed_action(.9,'resume',[])
        s.fixed_action(.9,'move',frames(19,6,1));self.assertEqual(s.input_ack,18)
        s.fixed_action(2,'move',frames(19,6,1));self.assertTrue(s.paused)
        s.fixed_action(2,'resume',[]);s.x=689
        s.fixed_action(2.1,'move',frames(19,6,1))
        self.assertEqual(s.step,2);self.assertEqual(s.input_ack,24);self.assertEqual(s.x,400)

    def test_fixed_warning_clock_and_collision(self):
        s=self.sim(3)
        for batch in range(151):
            frames=[{'seq':batch*6+i+1,'x':0,'y':0} for i in range(6)]
            s.fixed_action((batch+1)*.1,'move',frames)
            if s.step==4:break
        self.assertEqual(s.step,4)
        s=self.sim();s.x=870;s.y=450
        s.fixed_action(.25,'move',[{'seq':i+1,'x':1,'y':0} for i in range(15)])
        self.assertLessEqual(s.x,878);self.assertEqual(s.input_ack,15)

    def sim(self,step=1):
        s=TutorialSimulation({'training_step':step,'learned_steps':list(range(1,step))},0)
        s.tick(0,'resume');return s
    def tick(self,s,command='move',x=0,y=0,count=1):
        for _ in range(count):s.tick(s.last+.25,command,x,y)
    def test_actual_movement_and_interaction(self):
        s=self.sim();self.tick(s,'interact');self.assertEqual(s.step,1)
        self.tick(s,x=1,count=5);self.assertEqual(s.step,2);self.assertEqual(s.learned,[1])
        self.tick(s,'interact');self.assertEqual(s.step,2)
        self.tick(s,x=1,count=12);self.tick(s,'interact');self.assertEqual(s.step,3);self.assertEqual(s.task_count,1)
        self.assertFalse(s.walk(1000,450));self.assertFalse(s.walk(0,0))
    def test_pause_disconnect_and_full_warnings(self):
        s=self.sim(3);self.tick(s,count=20);self.assertEqual(s.timer,10)
        s.tick(s.last,'pause');self.tick(s,count=40);self.assertEqual(s.timer,10)
        s.tick(s.last,'resume');s.tick(s.last+50,'move');self.assertTrue(s.paused);self.assertEqual(s.timer,10)
        s.tick(s.last,'resume');self.tick(s,count=39);self.assertEqual(s.step,3)
        self.tick(s);self.assertEqual(s.step,4);self.assertEqual(s.identity,'attacker')
        self.tick(s,'attack');self.assertEqual(s.bot_health,3)
        self.tick(s,x=1,count=2);self.tick(s,'attack');self.assertEqual(s.bot_health,2);self.assertEqual(s.timer,15)
        self.tick(s,'attack',count=59);self.assertEqual(s.phase,'reverse_warning');self.assertEqual(s.bot_health,2)
        self.tick(s);self.assertEqual(s.identity,'defender')
        self.tick(s);self.assertEqual(s.phase,'stone');self.assertEqual(s.health,2)
        x=s.x;self.tick(s,'attack',x=1,count=7);self.assertEqual(s.x,x);self.assertEqual(s.step,4)
        self.tick(s);self.assertEqual(s.step,5);self.assertEqual(s.health,3)
    def test_patrol_instant_elimination_and_retry(self):
        s=self.sim(5);s.x=s.enemy_x;s.y=s.enemy_y;self.tick(s)
        self.assertFalse(s.alive);self.assertEqual(s.health,0)
        self.tick(s,'retry');self.assertTrue(s.alive);self.assertEqual(s.step,5);self.assertTrue(s.paused)
    def test_final_full_time_and_task_requirement(self):
        s=self.sim(6)
        # Move enemy away each frame to isolate timing from pursuit, tested separately.
        for _ in range(239):s.enemy_x=2300;self.tick(s)
        self.assertFalse(s.complete);self.assertEqual(s.timer,.25)
        s.task_count=0;s.enemy_x=2300;self.tick(s);self.assertFalse(s.complete)
        s.task_count=1;s.enemy_x=2300;self.tick(s);self.assertTrue(s.complete);self.assertEqual(s.learned,[1,2,3,4,5,6])
        s=self.sim(6);self.tick(s,count=10);s.enemy_x=s.x;s.enemy_y=s.y;self.tick(s);self.assertFalse(s.alive)
        self.tick(s,'retry');self.assertEqual(s.timer,60);self.assertTrue(s.paused)
    def test_persistence_and_unknown_checkpoint(self):
        with tempfile.TemporaryDirectory() as folder:
            path=os.path.join(folder,'state.sqlite3');s=LocalServer(('127.0.0.1',0),path)
            s.roles[('account','local-1')]=[{'role_id':'fixture-role','appearance_id':'appearance_female_01','training_step':4,'learned_steps':[1,2,3],'onboarding_completion_kind':'finished'}]
            s.mutations[('account','local-1','role','training-save','id')]=('payload',{'kind':'committed'})
            s.persist();s.server_close();s=LocalServer(('127.0.0.1',0),path)
            role=s.roles[('account','local-1')][0];self.assertEqual(TutorialSimulation(role,0).step,4)
            self.assertEqual(TutorialSimulation(role,0,True).step,1)
            self.assertEqual(s.mutations[('account','local-1','role','training-save','id')][1]['kind'],'committed');s.server_close()
        with self.assertRaises(ValueError):TutorialSimulation({'training_step':99},0)

class CharacterRecoveryTests(unittest.TestCase):
    request=ApiTests.request

    def setUp(self):
        self.directory=tempfile.TemporaryDirectory()
        self.path=os.path.join(self.directory.name,'characters.sqlite3')
        self.start_server()

    def start_server(self):
        self.server=LocalServer(('127.0.0.1',0),self.path)
        self.thread=threading.Thread(target=self.server.serve_forever,daemon=True)
        self.thread.start();self.base='http://127.0.0.1:'+str(self.server.server_port)

    def stop_server(self):
        self.server.shutdown();self.thread.join();self.server.server_close()

    def tearDown(self):
        self.stop_server();self.directory.cleanup()

    def login(self,key='ab'):
        code,result=self.request('/dev/login',{'acknowledge_test_mode':True,'policy_version':'local-test-v1','resume_key':key*32})
        self.assertEqual(code,200)
        return result['token']

    def create_payload(self,token,name='恢复角色',mid='create'):
        code,context=self.request('/character/context',{'server_id':'local-1'},token)
        self.assertEqual(code,200);self.assertEqual(context['recovery_version'],1)
        return {'server_id':'local-1','recovery_version':1,'session_handle':context['session_handle'],'context_version':context['context_version'],'mutation_id':mid,'appearance_id':'appearance_female_01','normalized_name':name}

    def status(self,token,operation='create',mid='create'):
        return self.request('/character/operation-status',{'server_id':'local-1','operation':operation,'mutation_id':mid},token)

    def test_lost_response_relogin_restart_and_scope(self):
        token=self.login();payload=self.create_payload(token)
        self.assertEqual(self.status(token)[1]['kind'],'not_received')
        created=self.request('/characters',payload,token)[1]  # Simulate losing this response at the client.
        self.assertEqual(created['kind'],'created')
        self.assertEqual(self.status(token)[1]['result'],created)
        self.assertEqual(self.status(self.login('cd'))[1]['kind'],'not_received')
        self.assertEqual(self.status(None)[0],401)
        new_token=self.login();new_payload=self.create_payload(new_token)
        self.assertEqual(self.request('/characters',{**payload,'session_handle':new_payload['session_handle']},new_token)[1],created)
        self.assertEqual(self.request('/characters',{**payload,'session_handle':new_payload['session_handle'],'normalized_name':'不同名字'},new_token)[0],409)
        entered=self.request('/character/enter',{'server_id':'local-1','session_handle':new_payload['session_handle'],'mutation_id':'enter','recovery_version':1,'role_id':created['role']['role_id']},new_token)[1]
        self.assertEqual(entered['kind'],'entered')
        self.stop_server();self.start_server()
        restored=self.login()
        self.assertEqual(self.status(restored)[1]['result'],created)
        self.assertEqual(self.status(restored,'enter','enter')[1]['result'],entered)
        self.assertEqual(len(next(iter(self.server.roles.values()))),1)

    def test_training_http_restart_recovery(self):
        token=self.login()
        created=self.request('/characters',self.create_payload(token),token)[1]
        scope={'server_id':'local-1','role_id':created['role']['role_id'],'tutorial_version':'1.0'}
        self.assertEqual(self.request('/lobby/open',scope,token)[0],409)
        state=self.request('/training/open',{**scope,'open_id':'before'},token)[1]
        save={**scope,'runtime_id':state['runtime_id'],'mutation_id':'original','expected_revision':state['progress_revision'],'kind':'skipped'}
        self.assertEqual(self.request('/training/status',save,token)[1]['kind'],'not_received')
        # Retain the receipt only as an oracle, not as input to recovery.
        code,receipt=self.request('/training/save',save,token)
        self.assertEqual(code,200)
        self.stop_server();self.start_server()
        self.assertEqual(self.request('/training/status',save,token)[0],401)
        token=self.login()
        self.assertEqual(self.request('/training/status',save,token),(200,{'kind':'committed','result':receipt}))
        self.assertEqual(self.request('/training/save',save,token),(200,receipt))
        self.assertEqual(self.request('/training/save',{**save,'kind':'finished'},token)[0],409)
        self.assertEqual(self.request('/training/status',save,self.login('cd'))[0],404)
        self.assertEqual(self.request('/lobby/open',scope,token)[1]['role']['onboarding_completion_kind'],'skipped')
        replay=self.request('/training/open',{**scope,'open_id':'replay','replay':True},token)[1]
        self.assertEqual(replay['step'],1)
        checkpoint={**scope,'runtime_id':replay['runtime_id'],'mutation_id':'checkpoint','expected_revision':replay['progress_revision'],'kind':'checkpoint'}
        self.assertEqual(self.request('/training/save',checkpoint,token)[0],200)
        self.stop_server();self.start_server();token=self.login()
        self.assertEqual(self.request('/training/status',checkpoint,token)[1]['kind'],'committed')
        self.assertEqual(self.request('/lobby/open',scope,token)[1]['role']['onboarding_completion_kind'],'skipped')

    def test_training_unsent_save_restart(self):
        token=self.login();created=self.request('/characters',self.create_payload(token),token)[1]
        scope={'server_id':'local-1','role_id':created['role']['role_id'],'tutorial_version':'1.0'}
        state=self.request('/training/open',{**scope,'open_id':'before'},token)[1]
        save={**scope,'runtime_id':state['runtime_id'],'mutation_id':'unsent','expected_revision':state['progress_revision'],'kind':'checkpoint'}
        self.stop_server();self.start_server();token=self.login()
        self.assertEqual(self.request('/training/status',save,token)[1]['kind'],'not_received')
        self.assertEqual(self.request('/training/save',save,token)[0],409)
        self.assertEqual(self.request('/training/status',save,token)[1]['kind'],'not_received')
        restored=self.request('/training/open',{**scope,'open_id':'after'},token)[1]
        self.assertNotEqual(restored['runtime_id'],state['runtime_id'])
        self.assertTrue(restored['paused']);self.assertFalse(restored['complete'])
        self.assertEqual(self.request('/lobby/open',scope,token)[0],409)

    def test_training_six_steps_http_to_lobby(self):
        now=[100.0]
        self.server.clock=lambda:now[0]
        token=self.login()
        created=self.request('/characters',self.create_payload(token),token)[1]
        scope={'server_id':'local-1','role_id':created['role']['role_id'],'tutorial_version':'1.0'}
        state=self.request('/training/open',{**scope,'open_id':'full-flow'},token)[1]
        visited={state['step']}

        def action(command='move', x=0, y=0):
            nonlocal state
            now[0]+=.25
            frames=[{'seq':state['input_ack']+i+1,'x':x,'y':y} for i in range(15)]
            payload={**scope,'runtime_id':state['runtime_id'],'seq':state['seq']+1,
                     'motion_version':2,'inputs':frames,'command':command}
            code,state=self.request('/training/action',payload,token)
            self.assertEqual(code,200);self.assertTrue(state['alive'],str(state))
            visited.add(state['step'])

        def move_to(x,y,step):
            for _ in range(120):
                if state['step']!=step or state['complete']:return
                dx=x-state['x'];dy=y-state['y']
                distance=(dx*dx+dy*dy)**.5
                if distance<2:return
                action(x=dx/max(65,distance),y=dy/max(65,distance))
            self.fail('Waypoint did not converge')

        action('resume')
        move_to(750,700,1);self.assertEqual(state['step'],2)
        move_to(1250,700,2);action('interact');self.assertEqual(state['step'],3)
        for _ in range(62):
            if state['step']!=3:break
            action()
        self.assertEqual(state['step'],4)
        move_to(930,800,4);action('attack')
        self.assertEqual(state['phase'],'reverse_warning')
        for _ in range(80):
            if state['step']!=4:break
            action()
        self.assertEqual(state['step'],5)
        for point in [(800,950),(1100,1200),(1500,1200),(1500,950),(1800,950),(1750,700)]:move_to(*point,5)
        self.assertEqual(state['step'],6)
        # Follow an obstacle-free circuit faster than the authoritative pursuer.
        for _ in range(8):
            for point in [(500,970),(2100,970),(2100,700),(500,700)]:
                if state['complete']:break
                move_to(*point,6)
            if state['complete']:break
        self.assertTrue(state['complete']);self.assertEqual(visited,set(range(1,7)))
        self.assertEqual(state['learned_steps'],list(range(1,7)))
        save={**scope,'runtime_id':state['runtime_id'],'mutation_id':'full-finish',
              'expected_revision':state['progress_revision'],'kind':'finished'}
        code,receipt=self.request('/training/save',save,token)
        self.assertEqual(code,200);self.assertEqual(receipt['completion_kind'],'finished')
        self.stop_server();self.start_server();token=self.login()
        self.assertEqual(self.request('/training/status',save,token)[1]['result'],receipt)
        self.assertEqual(self.request('/training/save',save,token)[1],receipt)
        self.assertEqual(self.request('/lobby/open',scope,token)[1]['role']['onboarding_completion_kind'],'finished')
        replay=self.request('/training/open',{**scope,'open_id':'replay-completed','replay':True},token)[1]
        self.assertEqual(replay['step'],1)
        checkpoint={**scope,'runtime_id':replay['runtime_id'],'mutation_id':'keep-finished',
                    'expected_revision':replay['progress_revision'],'kind':'checkpoint'}
        self.assertEqual(self.request('/training/save',checkpoint,token)[1]['completion_kind'],'finished')

    def test_fd07_groups_http_to_lobby(self):
        now=[100.0]
        self.server.clock=lambda:now[0]
        token=self.login()
        created=self.request('/characters',self.create_payload(token),token)[1]
        scope={'server_id':'local-1','role_id':created['role']['role_id'],'tutorial_version':'1.0','rules_version':'fd07-v1'}
        state=self.request('/training/open',{**scope,'open_id':'full-flow'},token)[1]
        visited={state['step']}

        def action(command='move', x=0, y=0):
            nonlocal state
            now[0]+=.25
            frames=[{'seq':state['input_ack']+i+1,'x':x,'y':y} for i in range(15)]
            payload={**scope,'runtime_id':state['runtime_id'],'seq':state['seq']+1,
                     'motion_version':2,'inputs':frames,'command':command}
            code,state=self.request('/training/action',payload,token)
            self.assertEqual(code,200);self.assertTrue(state['alive'],str(state))
            visited.add(state['step'])

        def move_to(x,y,step):
            for _ in range(120):
                if state['step']!=step or state['complete']:return
                dx=x-state['x'];dy=y-state['y']
                distance=(dx*dx+dy*dy)**.5
                if distance<2:return
                action(x=dx/max(65,distance),y=dy/max(65,distance))
            self.fail('Waypoint did not converge')

        action('resume')
        move_to(750,700,1);self.assertEqual(state['step'],1)
        action('map');self.assertTrue(state['paused']);self.assertTrue(state['map_opened'])
        action('resume');action();self.assertEqual(state['step'],2)
        move_to(1250,700,2);action('interact');self.assertEqual(state['step'],3)
        for _ in range(62):
            if state['step']!=3:break
            action()
        self.assertEqual(state['step'],4)
        move_to(930,800,4);action('attack')
        self.assertEqual(state['phase'],'reverse_warning')
        for _ in range(80):
            if state['phase']=='heal':break
            action()
        self.assertEqual(state['phase'],'heal');self.assertEqual(state['health'],2)
        move_to(state['target_x'],state['target_y'],4);action('interact')
        self.assertEqual(state['step'],5);self.assertEqual(state['health'],3)
        for point in [(800,950),(1100,1200),(1500,1200),(1500,950),(1800,950),(1750,700)]:move_to(*point,5)
        self.assertEqual(state['step'],6)
        self.assertEqual(self.request('/v1/tutorial',token=token)[1]['data']['stage_id'],'G03')
        self.assertFalse(state['submitted']);self.assertEqual(state['task_count'],0)
        premature={**scope,'runtime_id':state['runtime_id'],'mutation_id':'premature','expected_revision':state['progress_revision'],'kind':'finished'}
        self.assertEqual(self.request('/training/save',premature,token)[0],409)
        move_to(750,700,6);action('interact');self.assertEqual(state['phase'],'submit')
        self.assertEqual(state['task_count'],1);self.assertFalse(state['submitted'])
        move_to(750,970,6);move_to(2100,970,6);move_to(2100,700,6);move_to(1250,700,6);action('interact');self.assertTrue(state['submitted'])
        # Follow an obstacle-free circuit faster than the authoritative pursuer.
        for _ in range(8):
            for point in [(500,970),(2100,970),(2100,700),(500,700)]:
                if state['complete']:break
                move_to(*point,6)
            if state['complete']:break
        self.assertTrue(state['complete']);self.assertEqual(visited,set(range(1,7)))
        self.assertEqual(state['learned_steps'],list(range(1,7)))
        save={**scope,'runtime_id':state['runtime_id'],'mutation_id':'full-finish',
              'expected_revision':state['progress_revision'],'kind':'finished'}
        code,receipt=self.request('/training/save',save,token)
        self.assertEqual(code,200);self.assertEqual(receipt['completion_kind'],'completed')
        self.stop_server();self.start_server();token=self.login()
        self.assertEqual(self.request('/training/status',save,token)[1]['result'],receipt)
        self.assertEqual(self.request('/training/save',save,token)[1],receipt)
        self.assertEqual(self.request('/lobby/open',scope,token)[0],200)
        self.assertEqual(self.request('/v1/tutorial',token=token)[1]['data']['status'],'completed')
        replay=self.request('/training/open',{**scope,'open_id':'replay-completed','replay':True},token)[1]
        self.assertEqual(replay['step'],1)
        checkpoint={**scope,'runtime_id':replay['runtime_id'],'mutation_id':'keep-finished',
                    'expected_revision':replay['progress_revision'],'kind':'checkpoint'}
        self.assertEqual(self.request('/training/save',checkpoint,token)[1]['completion_kind'],'completed')

    def test_fd08_lobby_scope_unknown_capabilities_and_read_only(self):
        import copy
        token=self.login();other=self.login('cd')
        self.assertEqual(self.request('/v1/lobby')[0],401)
        self.assertEqual(self.request('/v1/lobby',token=token)[0],404)
        created=self.request('/characters',self.create_payload(token),token)[1]
        self.assertEqual(self.request('/v1/lobby',token=token)[1]['code'],'TUTORIAL_REQUIRED')
        self.request('/v1/tutorial/start',{'tutorial_version':'fd07-v1'},token)
        before=copy.deepcopy(self.server.roles);mutations=copy.deepcopy(self.server.mutations)
        data=self.request('/v1/lobby',token=token)[1]['data']
        self.assertEqual(data['profile']['role_id'],created['role']['role_id'])
        self.assertIsNone(data['wallet']);self.assertFalse(data['wallet_available'])
        self.assertEqual(data['development_summary'],{'available':True,'scope':'development','balance':'0','codex_ids':[],'results':[]})
        self.assertFalse(data['match_access']['allowed']);self.assertIsNone(data['match_access']['world_eligible_remaining'])
        self.assertFalse(data['results_available']);self.assertFalse(data['maps_available']);self.assertIsNone(data['unread_count'])
        self.assertEqual(self.request('/v1/lobby?role_id='+created['role']['role_id'],token=other)[0],400)
        self.assertEqual(self.request('/v1/lobby',token=other)[0],404)
        repeated=self.request('/v1/lobby',token=token)[1]['data']
        # Query timestamps may change; content revisions, profile and balances must not.
        for summary,key in (('world_summary','campaign'),('leaderboard_summary','ranking')):
            if repeated[summary].get(key) is not None:
                self.assertTrue(repeated[summary][key]['as_of'])
                repeated[summary][key]['as_of']=data[summary][key]['as_of']
        self.assertEqual(repeated,data)
        self.assertEqual(self.server.roles,before);self.assertEqual(self.server.mutations,mutations)
        self.server.profiles[(self.server.accounts[token],'development-main')]['player_id']='wrong'
        self.assertEqual(self.request('/v1/lobby',token=token)[1]['code'],'PROFILE_UNAVAILABLE')

    def test_codex_metadata_owned_scope_and_no_unpublished_ack(self):
        import copy
        token=self.login();other=self.login('cf');self.request('/v1/profile/roles',self.profile_payload(),token);self.request('/v1/profile/roles',self.profile_payload(),other)
        role=self.server.roles[(self.server.accounts[token],'local-1')][0]
        with self.server.db:self.server.db.execute('INSERT INTO development_codex VALUES(?,?,?)',(role['player_id'],'C006','test-fixture'))
        before=self.server.db.total_changes
        value=self.request('/v1/profile/codex',token=token)[1]['data'];self.assertEqual(len(value['items']),6);self.assertEqual(value['scope'],'development')
        item=value['items'][-1];self.assertEqual(item['category'],'LITERATURE');self.assertEqual(item['title'],'青龙偃月刀意象');self.assertTrue(item['unlocked']);self.assertTrue(item['story_available'])
        self.assertFalse(self.request('/v1/profile/codex',token=other)[1]['data']['items'][-1]['unlocked'])
        self.assertEqual(len(self.request('/v1/profile/codex?category=MYTH',token=token)[1]['data']['items']),3)
        self.assertEqual(self.request('/v1/profile/codex?category=ORIGINAL',token=token)[1]['data']['items'],[])
        for query in ['?category=wrong','?category=MYTH&category=RELIC','?owner=other']:
            self.assertEqual(self.request('/v1/profile/codex'+query,token=token)[0],400)
        content=self.request('/v1/content/codex/C006',token=token)[1]['data'];self.assertFalse(content['sources_available']);self.assertEqual(content['media'],[])
        self.assertEqual(self.request('/v1/content/codex/missing',token=token)[0],404)
        self.assertEqual(self.request('/v1/profile/codex/C006/ack',{'content_version':'unpublished'},token)[1]['code'],'CONTENT_VERSION_CHANGED')
        self.assertEqual(self.request('/v1/profile/codex')[0],401);self.assertEqual(self.server.db.total_changes,before)
        self.server.db.execute('DROP TABLE development_codex')
        self.assertEqual(self.request('/v1/profile/codex',token=token)[0],503)

    def test_codex_story_read_and_spirit_http(self):
        token=self.login();self.request('/v1/profile/roles',self.profile_payload(),token)
        role=self.server.roles[(self.server.accounts[token],'local-1')][0]
        path='/v1/profile/codex/C006/ack';data={'content_version':'fd22-draft-1'}
        self.assertEqual(self.request(path,data,token)[1]['code'],'CODEX_LOCKED')
        with self.server.db:self.server.db.execute('INSERT INTO development_codex VALUES(?,?,?)',(role['player_id'],'C006','fixture'))
        for _ in range(2):self.assertTrue(self.request(path,data,token)[1]['data']['acknowledged'])
        content=self.request('/v1/content/codex/C006',token=token)[1]['data']
        self.assertTrue(content['read']);self.assertEqual(len(content['cards']),4)
        self.assertFalse(self.request('/v1/profile/spirits',token=token)[1]['data']['items'][0]['unlocked'])
        self.assertEqual(self.request('/v1/profile/story-triggers/codex-C006/ack',{'trigger_version':'fd22-draft-1'},token)[0],200)
        self.assertTrue(self.request('/v1/content/codex/C006',token=token)[1]['data']['trigger_read'])
        page=self.request('/v1/profile/codex?limit=2',token=token)[1]['data'];self.assertEqual(page['next_cursor'],'2')

    def test_appearance_save_owned_versioned_and_recoverable(self):
        from unittest.mock import patch
        import sqlite3,copy
        token=self.login();other=self.login('ce')
        self.assertEqual(self.request('/v1/profile/appearance',token=token)[0],404)
        self.request('/v1/profile/roles',self.profile_payload(),token)
        data=self.request('/v1/profile/appearance',token=token)[1]['data'];self.assertEqual(data['entitlements'],['local-initial'])
        role=self.server.roles[(self.server.accounts[token],'local-1')][0];before=copy.deepcopy(role)
        payload={'slots':data['slots'],'expected_revision':data['revision']}
        self.assertNotIn('appearance_slots',role)
        self.assertEqual(self.request('/v1/profile/appearance',payload,other,'PUT')[0],404)
        self.assertEqual(self.request('/v1/profile/appearance',{**payload,'expected_revision':9},token,'PUT')[0],409)
        self.assertEqual(self.request('/v1/profile/appearance',{**payload,'slots':{**payload['slots'],'head':'unowned'}},token,'PUT')[0],409)
        self.assertEqual(self.request('/v1/profile/appearance',{**payload,'role_id':'other'},token,'PUT')[0],400)
        self.assertEqual(self.request('/v1/profile/appearance?owner=other',token=token)[0],400)
        with patch.object(self.server,'persist',side_effect=sqlite3.OperationalError('injected')):
            self.assertEqual(self.request('/v1/profile/appearance',payload,token,'PUT')[0],503)
        self.assertEqual(role,before)
        for _ in range(2):self.assertEqual(self.request('/v1/profile/appearance',payload,token,'PUT')[1]['data'],data)
        self.assertEqual(role['appearance_revision'],1);self.assertEqual(role['appearance_slots'],data['slots'])
        self.stop_server();self.start_server();token=self.login()
        self.assertEqual(self.request('/v1/profile/appearance',token=token)[1]['data'],data)

    def test_fd21_shop_http_purchase_save_and_restart(self):
        token=self.login();self.request('/v1/profile/roles',self.profile_payload(),token)
        role=self.server.roles[(self.server.accounts[token],'local-1')][0]
        with self.server.lock,self.server.db:self.server.db.execute('INSERT INTO development_wallets VALUES(?,?)',(role['player_id'],'50'))
        self.assertEqual(self.request('/v1/shop/offers')[0],401)
        self.assertEqual(self.request('/v1/shop/offers?player_id=other',token=token)[0],400)
        offers=self.request('/v1/shop/offers?cursor=0&limit=2',token=token)[1]['data'];self.assertEqual(len(offers['items']),2)
        buy={'offer_id':'demo-star-atlas','offer_version':1}
        self.assertEqual(self.request('/v1/shop/purchases',dict(buy,price='0'),token)[0],400)
        response=self.request('/v1/shop/purchases',buy,token);self.assertEqual(response[0],200,response);self.assertEqual(response[1]['data']['collection_coin'],'30')
        self.assertEqual(self.request('/v1/shop/purchases',buy,token)[1]['code'],'ALREADY_OWNED')
        a=self.request('/v1/profile/appearance',token=token)[1]['data'];self.assertIn('star-atlas',a['entitlements'])
        save={'slots':{'head':None,'outfit':'star-atlas','back':None},'expected_revision':a['revision']}
        response=self.request('/v1/profile/appearance',save,token,'PUT');self.assertEqual(response[0],200,response)
        self.assertEqual(response[1]['data']['revision'],2)
        self.stop_server();self.start_server();token=self.login()
        a=self.request('/v1/profile/appearance',token=token)[1]['data'];self.assertEqual(a['slots']['outfit'],'star-atlas')
        self.assertEqual(self.request('/v1/shop/offers',token=token)[1]['data']['collection_coin'],'30')
        with self.server.lock,self.server.db:self.server.db.execute("UPDATE development_wallets SET balance='unknown' WHERE player_id=?",(role['player_id'],))
        self.assertEqual(self.request('/v1/shop/offers',token=token)[0],503)

    def test_fd08_development_map_is_static_and_bridge_scoped(self):
        from unittest.mock import Mock
        from map_summary_generated import MAP_SUMMARY
        token=self.login();self.request('/v1/profile/roles',self.profile_payload(),token);self.request('/v1/tutorial/start',{'tutorial_version':'fd07-v1'},token)
        snapshot=self.request('/v1/lobby',token=token)[1]['data'];summary=snapshot['development_map']
        self.assertEqual({k:summary[k] for k in MAP_SUMMARY},MAP_SUMMARY)
        self.assertEqual(summary['scope'],'development');self.assertEqual(summary['room_preview_available'],self.server.room_bridge is not None and self.server.room_bridge.process.poll() is None);self.assertFalse(snapshot['maps_available'])
        self.assertNotIn('spawns',summary);self.assertNotIn('players',summary)
        original=self.server.room_bridge
        try:
            self.server.room_bridge=Mock();self.server.room_bridge.process.poll.return_value=None
            self.assertTrue(self.request('/v1/lobby',token=token)[1]['data']['development_map']['room_preview_available'])
            self.server.room_bridge.process.poll.return_value=1
            self.assertFalse(self.request('/v1/lobby',token=token)[1]['data']['development_map']['room_preview_available'])
        finally:self.server.room_bridge=original

    def test_fd08_development_ledger_ownership_and_failure(self):
        from unittest.mock import patch
        from test_development_settlement import handoff,start,sample
        token=self.login();other=self.login('cd')
        for t in (token,other):
            self.request('/characters',self.create_payload(t),t)
            self.request('/v1/tutorial/start',{'tutorial_version':'fd07-v1'},t)
        player=self.request('/v1/lobby',token=token)[1]['data']['profile']['player_id']
        rows=handoff(sample(player));self.server.development_settlement.started(start(rows));self.server.result_inbox.receive(rows);self.server.development_settlement.commit(rows['match_id'])
        own=self.request('/v1/lobby',token=token)[1]['data']['development_summary']
        self.assertEqual(own['balance'],'9');self.assertEqual(own['results'][0]['state'],'committed')
        notices=self.request('/v1/notifications',token=token)[1]['data']
        self.assertEqual(notices['unread_count'],1);identity=notices['items'][0]['notification_id']
        self.assertEqual(self.request('/v1/notifications/'+identity+'/read',{},other)[0],404)
        for _ in range(2):self.assertEqual(self.request('/v1/notifications/'+identity+'/read',{},token)[1]['data']['unread_count'],0)
        self.assertTrue(self.request('/v1/notifications',token=token)[1]['data']['items'][0]['read'])
        for query in ('?cursor=','?cursor=-1','?cursor=1&cursor=2','?owner=other'):
            self.assertEqual(self.request('/v1/notifications'+query,token=token)[0],400)
        self.assertEqual(self.request('/v1/notifications')[0],401)

        self.assertEqual(self.request('/v1/lobby',token=other)[1]['data']['development_summary']['results'],[])
        with patch.object(self.server.development_settlement,'lobby_summary',side_effect=ValueError('bad data')):
            status,reply=self.request('/v1/lobby',token=token)
            self.assertEqual(status,200);self.assertFalse(reply['data']['development_summary']['available'])

    def test_fd08_optional_summary_failures_are_independent(self):
        from unittest.mock import patch
        token=self.login();created=self.request('/characters',self.create_payload(token),token)[1]
        self.request('/v1/tutorial/start',{'tutorial_version':'fd07-v1'},token)
        rank=os.path.join(self.directory.name,'rank.json');campaign=os.path.join(self.directory.name,'campaign.json')
        ranking={'rank_board_id':'dev','season_id':'dev','scope':'global','revision':1,'as_of':'2026-10-08','rows':[{'role_id':created['role']['role_id'],'name':'本人','rank':1,'score':2}]}
        with open(rank,'w',encoding='utf-8') as out:json.dump(ranking,out)
        with patch.dict(os.environ,{'CR_RANKING_SNAPSHOT':rank,'CR_CAMPAIGN_SNAPSHOT':campaign}):
            data=self.request('/v1/lobby',token=token)[1]['data']
            self.assertEqual(data['world_summary']['kind'],'unavailable')
            self.assertEqual(data['leaderboard_summary']['ranking']['self']['role_id'],created['role']['role_id'])
            with open(rank,'w',encoding='utf-8') as out:out.write('{broken')
            data=self.request('/v1/lobby',token=token)[1]['data']
            self.assertEqual(data['leaderboard_summary']['kind'],'unavailable')
            self.assertEqual(data['profile']['role_id'],created['role']['role_id'])
            self.assertTrue(data['training_available'])
            world={'campaign_id':'qa-only','scope':'global','revision':1,'current':0,'target':100,'release_state':'collecting','next_zone_name':'测试区域','as_of':'test','stages':[{'zone_id':'qa','title':'测试区域','state':'collecting','category':'fiction'}]}
            with open(campaign,'w',encoding='utf-8') as out:json.dump(world,out)
            data=self.request('/v1/lobby',token=token)[1]['data']
            self.assertEqual(data['world_summary']['campaign'],world)
            self.assertEqual(data['leaderboard_summary']['kind'],'unavailable')

    def test_fd07_training_preserves_economy_and_existing_match(self):
        import copy
        token=self.login();role=self.request('/v1/profile/roles',self.profile_payload(),token)[1]['data']['role']
        version={'tutorial_version':'fd07-v1'}
        # No training route may write any formal or development reward/eligibility ledger.
        def economy():
            tables=[r[0] for r in self.server.db.execute("SELECT name FROM sqlite_master WHERE type='table'") if r[0].startswith(('fw_','development_','result_inbox','contribution_inbox'))]
            return {name:self.server.db.execute('SELECT * FROM "'+name+'" ORDER BY rowid').fetchall() for name in tables}
        with self.server.db:
            self.server.db.execute('INSERT INTO development_wallets VALUES(?,?)',(role['player_id'],'73'))
            self.server.db.execute('INSERT INTO development_codex VALUES(?,?,?)',(role['player_id'],'existing-entry','existing-match'))
            self.server.db.execute('INSERT INTO fw_wallets VALUES(?,?)',(role['player_id'],'900'))
            self.server.db.execute('INSERT INTO fw_codex VALUES(?,?)',(role['player_id'],'formal-existing-entry'))
        before=economy();profiles=copy.deepcopy(self.server.profiles)
        state=self.request('/v1/tutorial/start',version,token)[1]['data']
        for stage in ('G01','G02','G03'):
            state=self.request('/v1/tutorial/progress',{**version,'stage_id':stage,'status':'completed','expected_revision':state['revision']},token)[1]['data']
        self.assertEqual(state['status'],'completed');self.assertEqual(economy(),before)
        self.assertEqual(self.request('/v1/tutorial/skip',version,token)[1]['data']['status'],'completed')
        ticket=None
        if self.server.room_bridge:
            ticket=self.request('/v1/match/tickets',dict(map_id='M001',content_version='local-bundled-v1',protocol_version='local-test-v0'),token)[1]['data']['ticket_id']
        scope=dict(server_id='local-1',role_id=role['role_id'],tutorial_version='1.0',rules_version='fd07-v1',open_id='economy-replay',replay=True,motion_version=2)
        opened=self.request('/training/open',scope,token)
        self.assertEqual(opened[0],200);self.assertEqual(opened[1]['stage_id'],'G01')
        self.assertEqual(self.request('/v1/tutorial',token=token)[1]['data'],state)
        self.assertEqual(economy(),before);self.assertEqual(self.server.profiles,profiles)
        if ticket:self.assertEqual(self.request('/v1/match/current',token=token)[1]['data']['ticket_id'],ticket)

    def test_fd07_configuration_is_shared_and_not_persisted(self):
        from app import GroupTutorial
        token=self.login();created=self.request('/characters',self.create_payload(token),token)[1]
        first=self.request('/v1/tutorial/start',{'tutorial_version':'fd07-v1'},token)[1]['data']
        config=first['training_config'];self.assertEqual(config,GroupTutorial.config())
        self.assertEqual(config['stage_ids'],['G01','G02','G03'])
        self.assertEqual(config['identity_warning_seconds'],15)
        scope={'server_id':'local-1','role_id':created['role']['role_id'],'tutorial_version':'1.0','rules_version':'fd07-v1','open_id':'configured'}
        snapshot=self.request('/training/open',scope,token)[1]
        self.assertEqual(snapshot['training_config'],config)
        role=self.server.roles[(self.server.accounts[token],'local-1')][0]
        self.assertNotIn('training_config',role['fd07_tutorial'])
        self.assertEqual(self.request('/v1/tutorial/start',{'tutorial_version':'fd07-v1'},token)[1]['data'],first)
        config['stage_ids'].clear();self.assertEqual(GroupTutorial.config()['stage_ids'],['G01','G02','G03'])
        self.assertEqual(self.request('/v1/tutorial/start',{'tutorial_version':'fd07-v1','training_config':config},token)[0],400)

    def test_fd07_group_resume_skip_and_conflict(self):
        token=self.login();created=self.request('/characters',self.create_payload(token),token)[1]
        scope={'server_id':'local-1','role_id':created['role']['role_id'],'tutorial_version':'1.0','rules_version':'fd07-v1'}
        version={'tutorial_version':'fd07-v1'}
        self.request('/v1/tutorial/start',version,token)
        self.request('/v1/tutorial/progress',{**version,'stage_id':'G01','status':'completed','expected_revision':1},token)
        state=self.request('/training/open',{**scope,'open_id':'group-resume'},token)[1]
        self.assertEqual(state['step'],3);self.assertEqual(state['timer'],15)
        save={**scope,'runtime_id':state['runtime_id'],'mutation_id':'return-lobby','expected_revision':state['progress_revision'],'kind':'checkpoint'}
        self.assertEqual(self.request('/training/save',save,token)[0],200)
        self.assertEqual(self.request('/lobby/open',scope,token)[0],200)
        self.stop_server();self.start_server();token=self.login()
        state=self.request('/training/open',{**scope,'open_id':'after-restart'},token)[1]
        self.assertEqual(state['step'],3);self.assertTrue(state['paused']);self.assertEqual(state['timer'],15)
        action={**scope,'runtime_id':state['runtime_id'],'seq':1,'command':'resume'}
        self.assertEqual(self.request('/training/action',{**action,'rules_version':'legacy-six'},token)[1]['error'],'VERSION_CHANGED')
        self.request('/v1/tutorial/skip',version,token)
        self.assertEqual(self.request('/training/action',action,token)[1]['error'],'REVISION_CONFLICT')
        self.assertEqual(self.request('/lobby/open',scope,token)[0],200)
        replay=self.request('/training/open',{**scope,'open_id':'repeat'},token)[1]
        self.assertEqual(replay['step'],1)
        self.assertEqual(self.request('/v1/tutorial',token=token)[1]['data']['status'],'skipped')

    def test_fd07_group_failed_boundary_save(self):
        from unittest.mock import patch
        token=self.login();created=self.request('/characters',self.create_payload(token),token)[1]
        scope={'server_id':'local-1','role_id':created['role']['role_id'],'tutorial_version':'1.0','rules_version':'fd07-v1'}
        state=self.request('/training/open',{**scope,'open_id':'save-failure'},token)[1]
        key=(self.server.accounts[token],'local-1',scope['role_id'])
        runtime=self.server.runtimes[key][1]
        # Failure injection at the G01 boundary, not the full-flow acceptance path.
        runtime.step=2;runtime.reset();runtime.x=1250;runtime.y=700;runtime.paused=False
        with patch.object(self.server,'persist',side_effect=OSError('injected')):
            self.assertEqual(self.request('/training/action',{**scope,'runtime_id':state['runtime_id'],'seq':1,'command':'interact'},token)[0],503)
        self.assertNotIn(key,self.server.runtimes)
        self.assertEqual(self.request('/v1/tutorial',token=token)[1]['data']['stage_id'],'G01')
        restored=self.request('/training/open',{**scope,'open_id':'retry'},token)[1]
        self.assertEqual(restored['step'],1)

    def test_fd07_directional_training(self):
        from app import GroupTutorial
        def make(step=5):
            sim=GroupTutorial({},0);sim.danger_version=1;sim.step=step;sim.reset();sim.paused=False
            sim.enemy_x,sim.enemy_y=1250.,700.;sim.x,sim.y=1200.,700.
            sim.tick(.01,'move')
            self.assertEqual(sim.danger_phase,'telegraph');self.assertTrue(sim.alive)
            return sim
        def finish(sim):
            for _ in range(49):sim.tick(sim.last+1/60,'move')
        hit=make();position=(hit.enemy_x,hit.enemy_y);finish(hit)
        self.assertFalse(hit.alive);self.assertEqual(position,(hit.enemy_x,hit.enemy_y))
        dodge=make();aim=(dodge.danger_aim_x,dodge.danger_aim_y);dodge.x=1300.;finish(dodge)
        self.assertTrue(dodge.alive);self.assertEqual(aim,(dodge.danger_aim_x,dodge.danger_aim_y));self.assertEqual(dodge.danger_phase,'recover')
        far=make();far.x=1100.;finish(far);self.assertTrue(far.alive)
        paused=make();timer=paused.danger_timer;paused.tick(.1,'pause');paused.tick(.2,'move');self.assertEqual(paused.danger_timer,timer)
        paused.tick(.3,'resume');finish(paused);self.assertFalse(paused.alive)
        paused.tick(paused.last,'retry');self.assertTrue(paused.alive);self.assertEqual(paused.danger_phase,'idle')
        blocked=make();blocked.OBSTACLES=((1220,680,10,40),);finish(blocked);self.assertTrue(blocked.alive)
        final=make(6);finish(final);self.assertFalse(final.alive)
        # Survivors can still finish G03; submitting remains required.
        final=GroupTutorial({},0);final.danger_version=1;final.step=6;final.reset();final.paused=False
        final.x,final.y=final.target_x,final.target_y;final.tick(.01,'interact');self.assertEqual(final.phase,'submit')
        final.x,final.y=final.target_x,final.target_y;final.tick(.02,'interact');self.assertTrue(final.submitted)
        final.timer=.01;final.enemy_x=2300.;final.tick(.04,'move');self.assertTrue(final.complete)

    def test_fd07_danger_version_negotiation(self):
        token=self.login();created=self.request('/characters',self.create_payload(token),token)[1]
        scope=dict(server_id='local-1',role_id=created['role']['role_id'],tutorial_version='1.0',rules_version='fd07-v1',open_id='directional',danger_version=1)
        code,state=self.request('/training/open',scope,token);self.assertEqual(code,200);self.assertEqual(state['danger_version'],1)
        self.assertEqual(self.request('/training/open',{**scope,'danger_version':0},token)[0],409)
        self.assertEqual(self.request('/training/open',{**scope,'danger_version':2},token)[0],409)
        action={**scope,'runtime_id':state['runtime_id'],'seq':1,'command':'resume'}
        self.assertEqual(self.request('/training/action',{**action,'danger_version':0},token)[0],409)
        self.assertEqual(self.request('/training/action',action,token)[0],200)

    def test_live_lobby_modules_without_snapshot_files(self):
        from unittest.mock import patch
        token=self.login();self.request('/characters',self.create_payload(token),token)
        self.request('/v1/tutorial/start',{'tutorial_version':'fd07-v1'},token)
        with patch.dict(os.environ,{'CR_RANKING_SNAPSHOT':'','CR_CAMPAIGN_SNAPSHOT':''}):
            code,value=self.request('/v1/lobby',token=token);self.assertEqual(code,200)
            campaign=value['data']['world_summary']['campaign']
            self.assertEqual(len(campaign['stages']),9);self.assertEqual(campaign['current'],0)
            self.assertEqual(campaign['release_state'],'configuration_required')
            self.assertEqual(value['data']['leaderboard_summary']['ranking']['rows'],[])
            code,rank=self.request('/v1/leaderboards/overall?cursor=0&limit=20',token=token)
            self.assertEqual(code,200);self.assertEqual(rank['data']['scope'],'development')
            self.assertEqual(rank['data']['entries'],[])
            self.assertEqual(self.request('/v1/leaderboards/overall?cursor=100',token=token)[0],400)

    def test_live_ranking_joins_created_role_after_settlement(self):
        import time
        from test_development_settlement import handoff,sample,start,MATCH
        token=self.login();self.request('/characters',self.create_payload(token),token)
        profile=self.server.profiles[(self.server.accounts[token],'development-main')]
        self.assertNotIn('display_name',profile)
        player=profile['player_id'];event=handoff(sample(player));started=start(event);started['started_ms']=int(time.time()*1000)
        self.server.development_settlement.started(started)
        self.server.result_inbox.receive(event)
        self.assertTrue(self.server.development_settlement.commit(MATCH))
        code,rank=self.request('/v1/leaderboards/overall?cursor=0&limit=20',token=token)
        self.assertEqual(code,200);entry=rank['data']['self']
        self.assertEqual(entry['display_name'],'恢复角色');self.assertEqual(entry['rank'],1)
        self.assertEqual(entry['avatar_summary']['base_avatar_id'],'appearance_female_01')
        self.request('/v1/tutorial/skip',{'tutorial_version':'fd07-v1'},token)
        scope={'server_id':'local-1','role_id':profile['role_id'],'page_instance_id':'rank-check','request_id':'rank-check'}
        code,lobby=self.request('/lobby/ranking',scope,token)
        self.assertEqual(code,200);self.assertEqual(lobby['ranking']['self']['name'],'恢复角色')
        self.assertEqual(self.server.db.execute('SELECT count(*) FROM development_wallet_entries').fetchone()[0],1)
        role=self.server.world_roles(self.server.accounts[token],'development-main')[0]
        name=role.pop('display_name')
        try:
            status,error=self.request('/v1/leaderboards/overall',token=token)
            self.assertEqual(status,503);self.assertEqual(error['code'],'RANKING_UNAVAILABLE')
        finally:role['display_name']=name
        self.assertEqual(self.request('/v1/leaderboards/overall',token=token)[0],200)
        if os.environ.get('CR_RANKING_WIRE_EVIDENCE'):
            from pathlib import Path
            Path(os.environ['CR_RANKING_WIRE_EVIDENCE']).write_text(json.dumps(rank,ensure_ascii=False),encoding='utf-8')

    def test_fd07_map_discards_movement_budget(self):
        from app import GroupTutorial
        simulation=GroupTutorial({},0);simulation.fixed_action(0,'resume',[])
        simulation.fixed_action(.5,'map',[{'seq':1,'x':1,'y':0}])
        self.assertTrue(simulation.map_opened);self.assertTrue(simulation.paused)
        self.assertEqual(simulation.x,400);self.assertEqual(simulation.input_credit,0)
        simulation.fixed_action(10,'resume',[])
        simulation.fixed_action(10,'move',[{'seq':1,'x':1,'y':0}])
        self.assertEqual(simulation.x,400)
        with self.assertRaises(ValueError):GroupTutorial({'fd07_tutorial':{'tutorial_version':'fd07-v1','stage_id':'G01','status':'in_progress','revision':None}},0)

    def test_fd07_sequence_restart_and_no_rewards(self):
        import copy
        token=self.login();self.request('/v1/profile/roles',self.profile_payload(),token)
        role=self.server.roles[(self.server.accounts[token],'local-1')][0];before=copy.deepcopy(role);profiles=copy.deepcopy(self.server.profiles)
        version={'tutorial_version':'fd07-v1'}
        self.assertEqual(self.request('/v1/tutorial',token=token)[1]['data']['status'],'not_started');self.assertEqual(role['fd07_tutorial']['status'],'not_started');self.assertEqual(role['fd07_tutorial']['revision'],0)
        started=self.request('/v1/tutorial/start',version,token)[1]['data'];self.assertEqual(started['revision'],1)
        self.assertEqual(self.request('/v1/tutorial/start',version,token)[1]['data'],started)
        def complete(stage,revision):return self.request('/v1/tutorial/progress',{**version,'stage_id':stage,'status':'completed','expected_revision':revision},token)
        self.assertEqual(complete('G03',1)[1]['code'],'STAGE_ORDER_INVALID')
        self.assertEqual(complete('G01',1)[1]['data']['stage_id'],'G02')
        self.assertEqual(complete('G01',1)[1]['code'],'REVISION_CONFLICT')
        self.stop_server();self.start_server();token=self.login()
        restored=self.request('/v1/tutorial/start',version,token)[1]['data'];self.assertEqual(restored['stage_id'],'G02');self.assertEqual(restored['revision'],2)
        self.assertEqual(complete('G02',2)[1]['data']['stage_id'],'G03')
        done=complete('G03',3)[1]['data'];self.assertEqual(done['status'],'completed');self.assertEqual(done['revision'],4)
        self.assertEqual(self.request('/v1/tutorial/skip',version,token)[1]['data'],done)
        self.assertEqual(self.request('/v1/tutorial/start',version,token)[1]['data'],done)
        after=copy.deepcopy(self.server.roles[(self.server.accounts[token],'local-1')][0]);after.pop('fd07_tutorial');before.pop('fd07_tutorial')
        self.assertEqual(after,before);self.assertEqual(self.server.profiles,profiles)

    def test_fd07_skip_errors_and_failed_save(self):
        from unittest.mock import patch
        token=self.login();other=self.login('cd');version={'tutorial_version':'fd07-v1'}
        self.assertEqual(self.request('/v1/tutorial')[0],401)
        self.assertEqual(self.request('/v1/tutorial',token=other)[0],404)
        self.request('/v1/profile/roles',self.profile_payload(),token)
        self.assertEqual(self.request('/v1/tutorial/start',{**version,'player_id':'other'},token)[0],400)
        self.assertEqual(self.request('/v1/tutorial/start',{'tutorial_version':'1.0'},token)[0],409)
        self.assertEqual(self.request('/v1/tutorial?player_id=other',token=token)[0],400)
        progress={**version,'stage_id':'G01','status':'completed','expected_revision':0}
        self.assertEqual(self.request('/v1/tutorial/progress',progress,token)[0],409)
        self.assertEqual(self.request('/v1/tutorial/progress',{**progress,'expected_revision':True},token)[0],400)
        role=self.server.roles[(self.server.accounts[token],'local-1')][0]
        with patch.object(self.server,'persist',side_effect=OSError('test failure')):
            self.assertEqual(self.request('/v1/tutorial/start',version,token)[0],503)
        self.assertEqual(role['fd07_tutorial']['status'],'not_started');self.assertEqual(role['fd07_tutorial']['revision'],0)
        role['can_skip']=False;self.assertEqual(self.request('/v1/tutorial/skip',version,token)[0],409);role['can_skip']=True
        skipped=self.request('/v1/tutorial/skip',version,token)[1]['data'];self.assertEqual(skipped['status'],'skipped')
        self.assertEqual(self.request('/v1/tutorial/skip',version,token)[1]['data'],skipped)
        self.assertEqual(self.request('/v1/tutorial/start',version,token)[1]['data'],skipped)
        self.assertEqual(self.request('/v1/tutorial',token=other)[0],404)
        role['fd07_tutorial']['stage_id']='bad'
        self.assertEqual(self.request('/v1/tutorial',token=token)[1]['code'],'TUTORIAL_STATE_UNAVAILABLE')
        self.assertEqual(role['fd07_tutorial']['stage_id'],'bad')

    def test_fd07_concurrent_progress_only_advances_once(self):
        from concurrent.futures import ThreadPoolExecutor
        token=self.login();self.request('/v1/profile/roles',self.profile_payload(),token)
        version={'tutorial_version':'fd07-v1'};self.request('/v1/tutorial/start',version,token)
        data={**version,'stage_id':'G01','status':'completed','expected_revision':1}
        with ThreadPoolExecutor(max_workers=2) as pool:
            results=list(pool.map(lambda _:self.request('/v1/tutorial/progress',data,token),range(2)))
        self.assertEqual(sorted(r[0] for r in results),[200,409])
        value=self.request('/v1/tutorial',token=token)[1]['data'];self.assertEqual(value['stage_id'],'G02');self.assertEqual(value['revision'],2)

    def test_entry_central_profile_scope_and_restore(self):
        from formal_world import FormalWorldStore
        from unittest.mock import Mock,patch
        token=self.login();account=self.server.accounts[token]
        self.server.formal_world=FormalWorldStore(self.server.db,{'s1':'central-world','s2':'central-world'})
        self.server.formal_world.provision(account,'s1','central-player',dict(role_id='central-role',display_name='中央角色',base_avatar_id='appearance_male_01',appearance={'outfit_id':'initial'},onboarding_state='completed',onboarding_checkpoint='G03'))
        payload=dict(server_id='s1',role_id='central-role',client_build=1,manifest_version='local-bundled-v1',protocol_version='local-test-v0')
        bridge=Mock();bridge.call.return_value=dict(active=None,recovery=None)
        with patch.object(self.server,'room_bridge',bridge):
            first=self.request('/v1/sessions/enter',payload,token)[1]['data']
            second=self.request('/v1/sessions/enter',{**payload,'server_id':'s2'},token)[1]['data']
            self.assertEqual(first['entry_state'],'lobby');self.assertEqual(first['player_snapshot'],second['player_snapshot'])
            self.assertEqual(first['player_snapshot']['player_id'],'central-player')
            import sqlite3
            with patch.object(self.server.formal_world,'profile',side_effect=sqlite3.OperationalError('wallet timeout')):
                degraded=self.request('/v1/sessions/enter',payload,token)[1]['data']
                self.assertEqual(degraded['entry_state'],'lobby');self.assertIsNone(degraded['player_snapshot']['coins']);self.assertFalse(degraded['player_snapshot']['wallet_available'])

            self.assertEqual(self.request('/v1/sessions/enter',{**payload,'role_id':'forged'},token)[0],404)
        with patch.object(self.server,'room_bridge',None):self.assertEqual(self.request('/v1/sessions/enter',payload,token)[1]['code'],'MATCH_STATUS_UNAVAILABLE')
        self.assertFalse(self.server.roles);self.assertFalse(self.server.profiles)

    def test_entry_recovery_routes_failures_and_history(self):
        from unittest.mock import Mock,patch
        from room_bridge import RoomError
        import sqlite3,copy
        token=self.login();role=self.request('/v1/profile/roles',self.profile_payload(),token)[1]['data']['role']
        self.request('/v1/tutorial/skip',{'tutorial_version':'fd07-v1'},token)
        payload=dict(server_id='local-1',role_id=role['role_id'],client_build=1,manifest_version='local-bundled-v1',protocol_version='local-test-v0')
        path='/v1/sessions/enter';match='11111111-1111-1111-1111-111111111111'
        active=dict(ticket_id=match,match_id=match,actor_id=role['player_id'],world_id='development-main',status='started',alive=True)
        bridge=Mock();bridge.call.return_value=dict(active=active,recovery=None)
        before=copy.deepcopy((self.server.roles,self.server.profiles,self.server.mutations,self.server.server_selections))
        with patch.object(self.server,'room_bridge',bridge):
            for _ in range(2):
                result=self.request(path,payload,token)[1]['data'];self.assertEqual(result['entry_state'],'reconnect');self.assertEqual(result['active_match']['actor_id'],role['player_id'])
            for status in ('waiting','assigned','loading','ready'):
                active['status']=status;self.assertEqual(self.request(path,payload,token)[1]['data']['entry_state'],'reconnect')
            active.update(status='started',alive=False)
            self.assertEqual(self.request(path,payload,token)[1]['data']['entry_state'],'lobby')
            bridge.call.return_value=dict(active=None,recovery=dict(match_id=match,status='finished',world_id='development-main'))
            self.assertEqual(self.request(path,{**payload,'recovery_match_id':match},token)[1]['data']['entry_state'],'result')
            self.assertEqual(self.request(path,payload,token)[1]['data']['entry_state'],'lobby')
            bridge.call.return_value=dict(active=active,recovery=None);active.update(alive=True,world_id='foreign')
            self.assertEqual(self.request(path,payload,token)[1]['code'],'ACTIVE_MATCH_CONFLICT')
            bridge.call.side_effect=RoomError('MATCH_SERVICE_UNAVAILABLE')
            self.assertEqual(self.request(path,payload,token)[1]['code'],'MATCH_STATUS_UNAVAILABLE')
            bridge.call.side_effect=None;bridge.call.return_value=dict(active=None,recovery=None)
            with patch.object(self.server.development_settlement,'lobby_summary',side_effect=sqlite3.OperationalError('timeout')):
                result=self.request(path,payload,token)[1]['data'];self.assertIsNone(result['player_snapshot']['coins']);self.assertFalse(result['player_snapshot']['wallet_available']);self.assertFalse(result['results_available'])
        self.assertEqual(before,(self.server.roles,self.server.profiles,self.server.mutations,self.server.server_selections))

    def test_session_entry_current_state_and_no_side_effects(self):
        import copy
        token=self.login();created=self.request('/v1/profile/roles',self.profile_payload(),token)[1]['data'];role=created['role']
        data={'server_id':'local-1','role_id':role['role_id'],'client_build':1,'manifest_version':'local-bundled-v1','protocol_version':'local-test-v0'}
        before=copy.deepcopy((self.server.roles,self.server.profiles,self.server.mutations,self.server.server_selections))
        for _ in range(2):
            code,reply=self.request('/v1/sessions/enter',data,token);self.assertEqual(code,200);value=reply['data']
            self.assertEqual(value['entry_state'],'tutorial');self.assertEqual(value['player_snapshot']['player_id'],role['player_id'])
            self.assertEqual(value['player_snapshot']['coins'],'0');self.assertTrue(value['player_snapshot']['wallet_available'])
            self.assertFalse(value['matching_available']);self.assertEqual(value['match_status_available'],self.server.room_bridge is not None);self.assertTrue(value['results_available'])
        self.assertEqual(before,(self.server.roles,self.server.profiles,self.server.mutations,self.server.server_selections))
        scope={'server_id':'local-1','role_id':role['role_id'],'mutation_id':'skip-for-entry','expected_revision':0}
        self.assertEqual(self.request('/tutorial/skip',scope,token)[0],200)
        value=self.request('/v1/sessions/enter',data,token)[1]['data'];self.assertEqual(value['entry_state'],'lobby');self.assertEqual(value['tutorial_state']['revision'],1)
        self.stop_server();self.start_server();token=self.login()
        self.assertEqual(self.request('/v1/sessions/enter',data,token)[1]['data']['entry_state'],'lobby')
        self.assertEqual(self.request('/v1/profile/roles?world_id=development-main',token=token)[1]['data']['profile']['default_entitlements'],['local-initial'])

    def test_session_entry_rejects_invalid_scope_versions_and_profiles(self):
        import copy
        from unittest.mock import patch
        from app import bootstrap_config,server_catalog
        token=self.login();other=self.login('cd');role=self.request('/v1/profile/roles',self.profile_payload(),token)[1]['data']['role']
        data={'server_id':'local-1','role_id':role['role_id'],'client_build':1,'manifest_version':'local-bundled-v1','protocol_version':'local-test-v0'};path='/v1/sessions/enter'
        self.assertEqual(self.request(path,data)[0],401);self.assertEqual(self.request(path,data,other)[0],404)
        for change in ({'role_id':'other'},{'server_id':'other'}):self.assertEqual(self.request(path,{**data,**change},token)[0],404)
        for change in ({'client_build':True},{'client_build':0},{'manifest_version':''},{'role_id':[]},{'world_id':'forged'}):self.assertEqual(self.request(path,{**data,**change},token)[0],400)
        for change in ({'manifest_version':'old'},{'protocol_version':'wrong'}):
            result=self.request(path,{**data,**change},token)[1]['data'];self.assertEqual(result['entry_state'],'update_required');self.assertNotIn('player_snapshot',result)
        config=bootstrap_config();config['min_client_build']=2
        with patch('app.bootstrap_config',return_value=config):self.assertEqual(self.request(path,data,token)[1]['data']['entry_state'],'update_required')
        catalog=server_catalog();catalog['status']='maintenance'
        with patch('app.server_catalog',return_value=catalog):self.assertEqual(self.request(path,data,token)[0],409)
        with patch('app.bootstrap_config',side_effect=OSError('offline')):self.assertEqual(self.request(path,data,token)[0],503)
        account=self.server.accounts[token];key=(account,'development-main');profile=self.server.profiles.pop(key)
        before=copy.deepcopy(self.server.roles)
        self.assertEqual(self.request(path,data,token)[1]['code'],'PROFILE_UNAVAILABLE');self.assertEqual(self.server.roles,before);self.assertNotIn(key,self.server.profiles)
        self.server.profiles[key]=profile;stored=self.server.roles[(account,'local-1')][0]
        for field,value in [('world_id','foreign'),('player_id','foreign'),('onboarding_state','unknown')]:
            old=stored[field];stored[field]=value
            self.assertEqual(self.request(path,data,token)[1]['code'],'PROFILE_UNAVAILABLE');stored[field]=old
        self.assertEqual(self.request(path,data,token)[1]['data']['entry_state'],'tutorial')

    def profile_payload(self,mid='profile-create'):
        return {'world_id':'development-main','display_name':'世界旅者','base_avatar_id':'appearance_female_01','mutation_id':mid}

    def test_profile_authority_idempotency_and_restart(self):
        token=self.login();other=self.login('cd');path='/v1/profile/roles';query=path+'?world_id=development-main';data=self.profile_payload()
        self.assertEqual(self.request(query)[0],401)
        empty=self.request(query,token=token)[1]['data'];self.assertIsNone(empty['profile']);self.assertEqual(empty['roles'],[])
        for raw in (query+'&world_id=development-main',path+'?x=y'):self.assertEqual(self.request(raw,token=token)[0],400)
        self.assertEqual(self.request(path+'?world_id=forged',token=token)[0],404)
        self.assertEqual(self.request(path,{**data,'world_id':'forged'},token)[0],404)
        self.assertEqual(self.request(path,{**data,'player_id':'forged'},token)[0],400)
        bad=self.request(path,{**data,'mutation_id':'bad-avatar','base_avatar_id':'unowned'},token)[1]['data']
        self.assertEqual(bad['error']['code'],'APPEARANCE_UNAVAILABLE');self.assertIsNone(self.request(query,token=token)[1]['data']['profile'])
        created=self.request(path,data,token)[1]['data'];role=created['role'];profile=created['profile']
        self.assertEqual(created['kind'],'created');self.assertEqual(profile['default_entitlements'],['local-initial'])
        self.assertEqual(role['player_id'],profile['player_id']);self.assertIsNotNone(role['created_at'])
        self.assertEqual(role['onboarding_state'],'not_started')
        self.assertEqual(self.request(path,data,token)[1]['data'],created)
        self.assertEqual(self.request(path,{**data,'display_name':'另一个人'},token)[0],409)
        self.assertEqual(self.request(path+'/'+role['role_id'],token=other)[0],404)
        self.assertEqual(self.request(path+'/'+role['role_id'],token=token)[1]['data']['profile'],profile)
        self.stop_server();self.start_server();token=self.login()
        restored=self.request(query,token=token)[1]['data']
        self.assertEqual(restored['profile'],profile);self.assertEqual(restored['roles'],[role])
        self.assertEqual(self.request(path,data,token)[1]['data'],created)
        self.assertEqual(self.server.db.execute('SELECT count(*) FROM world_profiles').fetchone()[0],1)

    def test_profile_concurrent_legacy_and_v1_create(self):
        from concurrent.futures import ThreadPoolExecutor
        token=self.login();legacy=self.create_payload(token);v1=self.profile_payload()
        with ThreadPoolExecutor(max_workers=2) as pool:
            old=pool.submit(self.request,'/characters',legacy,token)
            new=pool.submit(self.request,'/v1/profile/roles',v1,token)
            results=[old.result()[1],new.result()[1]['data']]
        self.assertEqual(sorted(r['kind'] for r in results),['created','rejected'])
        self.assertEqual(next(r for r in results if r['kind']=='rejected')['error']['code'],'ROLE_LIMIT')
        snapshot=self.request('/v1/profile/roles?world_id=development-main',token=token)[1]['data']
        self.assertEqual(len(snapshot['roles']),1);self.assertEqual(snapshot['profile']['default_entitlements'],['local-initial'])
        initial=snapshot['roles'][0]['fd07_tutorial']
        self.assertEqual(initial,{'player_id':snapshot['profile']['player_id'],'tutorial_version':'fd07-v1','stage_id':'G01','status':'not_started','revision':0,'updated_at':None})
        import sqlite3
        with self.assertRaises(sqlite3.IntegrityError):
            with self.server.db:self.server.db.execute('INSERT INTO world_profiles SELECT * FROM world_profiles')

    def test_nickname_config_rules_and_unavailable_retry(self):
        from unittest.mock import patch
        token=self.login();payload=self.profile_payload();legacy=self.create_payload(token)
        with tempfile.TemporaryDirectory() as folder,patch.dict(os.environ,{'CR_NICKNAME_RULES':os.path.join(folder,'rules.json')}):
            path=os.environ['CR_NICKNAME_RULES']
            before=dict(self.server.mutations)
            self.assertEqual(self.request('/v1/profile/roles',payload,token)[0],503)
            self.assertEqual(self.request('/characters',legacy,token)[0],503)
            self.assertEqual(self.server.mutations,before)
            with open(path,'w',encoding='utf-8') as f:json.dump({'version':'qa-1','blocked_exact':['ＡＢ'],'blocked_contains':['测试禁词']},f)
            rejected=self.request('/v1/profile/roles',{**payload,'display_name':' ab ','mutation_id':'blocked'},token)[1]['data']
            self.assertEqual(rejected['error']['code'],'NAME_REJECTED')
            rejected=self.request('/characters',{**legacy,'normalized_name':'测试禁词甲','mutation_id':'blocked-old'},token)[1]
            self.assertEqual(rejected['error']['code'],'NAME_REJECTED')
            self.assertIsNone(self.request('/v1/profile/roles?world_id=development-main',token=token)[1]['data']['profile'])
            with open(path,'w') as f:f.write('{}')
            self.assertEqual(self.request('/v1/profile/roles',payload,token)[0],503)
            with open(path,'w') as f:json.dump({'version':'qa-2','blocked_exact':[],'blocked_contains':[]},f)
            self.assertEqual(self.request('/v1/profile/roles',payload,token)[1]['data']['kind'],'created')

    def test_profile_document_three_fields_are_retry_safe(self):
        token=self.login();payload=self.profile_payload();payload.pop('mutation_id')
        first=self.request('/v1/profile/roles',payload,token)
        self.assertEqual(first[0],200);self.assertEqual(first[1]['data']['kind'],'created')
        self.assertEqual(self.request('/v1/profile/roles',payload,token)[1]['data'],first[1]['data'])
        self.assertEqual(self.server.db.execute('SELECT count(*) FROM world_profiles').fetchone()[0],1)

    def test_stale_writer_cannot_replace_world_role(self):
        import sqlite3
        with tempfile.TemporaryDirectory() as folder:
            path=os.path.join(folder,'writers.sqlite3')
            first=LocalServer(('127.0.0.1',0),path);second=LocalServer(('127.0.0.1',0),path)
            try:
                for server in (first,second):server.roles[('account','local-1')]=[server.role_record('account','同名旅者','appearance_male_01')]
                first.persist();role=first.roles[('account','local-1')][0]
                with self.assertRaises(sqlite3.IntegrityError):second.persist()
                self.assertEqual(second.profiles,{})
                with closing(sqlite3.connect(path)) as db:
                    self.assertEqual(db.execute('SELECT role_id FROM world_profiles').fetchone()[0],role['role_id'])
                    self.assertEqual(json.loads(db.execute('SELECT body FROM state').fetchone()[0])['roles'][0][1][0]['role_id'],role['role_id'])
            finally:first.server_close();second.server_close()

    def test_profile_transaction_failure_rolls_back_sql_and_memory(self):
        token=self.login();data=self.profile_payload()
        # Fail after the profile INSERT but before the legacy state snapshot commit.
        self.server.db.execute("CREATE TRIGGER fail_snapshot BEFORE INSERT ON state BEGIN SELECT RAISE(ABORT,'test failure'); END")
        self.assertEqual(self.request('/v1/profile/roles',data,token)[0],503)
        self.assertEqual(self.server.profiles,{})
        self.assertEqual(self.server.db.execute('SELECT count(*) FROM world_profiles').fetchone()[0],0)
        self.assertEqual(sum(map(len,self.server.roles.values())),0)
        self.assertFalse(any(key[2]=='/v1/profile/roles' for key in self.server.mutations))
        self.server.db.execute('DROP TRIGGER fail_snapshot')
        self.assertEqual(self.request('/v1/profile/roles',data,token)[1]['data']['kind'],'created')

    def test_legacy_profile_migration_and_conflict_fail_closed(self):
        import sqlite3,copy
        with tempfile.TemporaryDirectory() as directory:
            path=os.path.join(directory,'legacy.sqlite3')
            old={'role_id':'legacy-id','display_name':'旧'*12,'appearance_id':'appearance_male_01','onboarding_state':'completed','onboarding_checkpoint':'tutorial_end','progress_revision':7}
            state={'roles':[[['account','local-1'],[old]]],'mutations':[]}
            def write(value):
                with closing(sqlite3.connect(path)) as db:
                    db.execute('CREATE TABLE IF NOT EXISTS state(id INTEGER PRIMARY KEY,body TEXT NOT NULL)')
                    db.execute('INSERT OR REPLACE INTO state VALUES(1,?)',(json.dumps(value),));db.commit()
            write(state)
            server=LocalServer(('127.0.0.1',0),path)
            try:
                role=server.roles[('account','local-1')][0]
                for key,value in old.items():self.assertEqual(role[key],value)
                self.assertIsNone(role['created_at']);player=role['player_id']
                self.assertEqual(server.profiles[('account','development-main')]['default_entitlements'],['local-initial'])
            finally:server.server_close()
            server=LocalServer(('127.0.0.1',0),path)
            self.assertEqual(server.roles[('account','local-1')][0]['player_id'],player);server.server_close()
            conflict=copy.deepcopy(state);conflict['roles'][0][1].append({**old,'role_id':'second-id'})
            write(conflict)
            with self.assertRaises(sqlite3.IntegrityError):LocalServer(('127.0.0.1',0),path)
            with closing(sqlite3.connect(path)) as db:self.assertEqual(json.loads(db.execute('SELECT body FROM state').fetchone()[0]),conflict)

    def test_duplicate_names_have_distinct_roles(self):
        from concurrent.futures import ThreadPoolExecutor
        tokens=[self.login('ab'),self.login('cd')]
        payloads=[self.create_payload(tokens[0],'ＲＡＣＥ'),self.create_payload(tokens[1],'RACE')]
        with ThreadPoolExecutor(max_workers=2) as pool:
            results=list(pool.map(lambda pair:self.request('/characters',pair[1],pair[0]),zip(tokens,payloads)))
        self.assertEqual([r[1]['kind'] for r in results],['created','created'])
        self.assertEqual([r[1]['role']['display_name'] for r in results],['RACE','RACE'])
        self.assertNotEqual(results[0][1]['role']['role_id'],results[1][1]['role']['role_id'])
        for token,(_,result) in zip(tokens,results):self.assertEqual(self.status(token)[1]['result'],result)

    def test_nickname_boundaries_and_legacy_role(self):
        from app import Handler
        for raw,expected in [('  ＡＢ  ','AB'),('中文','中文'),('é文','é文'),('𠀀文','𠀀文'),('文'*10,'文'*10),('١文','١文')]:
            self.assertEqual(Handler.nickname(raw),(expected,None))
        for raw in ['', '文','文'*11,'文 名','文😀','文_名','文\ud800',[],123]:
            self.assertIsNotNone(Handler.nickname(raw)[1])
        token=self.login();payload=self.create_payload(token,'文'*11)
        self.assertEqual(self.request('/characters',payload,token)[1]['error']['code'],'NAME_LENGTH')
        self.assertEqual(self.request('/character/context',{'server_id':'local-1'},token)[1]['defaults']['max_name_length'],10)
        payload=self.create_payload(token,'旧角色','legacy-role')
        result=self.request('/characters',payload,token)[1]
        account=self.server.accounts[token]
        self.server.roles[(account,'local-1')][0]['display_name']='旧'*12
        self.server.persist()
        context=self.request('/character/context',{'server_id':'local-1'},token)[1]
        self.assertEqual(context['roles'][0]['display_name'],'旧'*12)
        self.assertEqual(self.request('/characters',payload,token)[1],result)

    def test_storage_failure_rolls_back_and_same_id_recovers(self):
        from unittest.mock import patch
        import sqlite3
        token=self.login();payload=self.create_payload(token)
        with patch.object(self.server,'persist',side_effect=sqlite3.OperationalError('test-only')):
            self.assertEqual(self.request('/characters',payload,token)[0],503)
        self.assertEqual(self.status(token)[1]['kind'],'not_received')
        self.assertEqual(sum(map(len,self.server.roles.values())),0)
        result=self.request('/characters',payload,token)[1]
        self.assertEqual(result['kind'],'created')
        self.assertEqual(self.status(token)[1]['result'],result)

    def test_lease_expiry_rejected_context_and_invalid_requests(self):
        token=self.login();payload=self.create_payload(token)
        self.server.leases[payload['session_handle']]=(self.server.accounts[token],'local-1',0)
        self.assertEqual(self.request('/characters',payload,token)[0],409)
        self.assertEqual(self.status(token)[1]['kind'],'not_received')
        renewed=self.create_payload(token)
        rejected=self.request('/characters',{**renewed,'context_version':'stale'},token)[1]
        self.assertEqual(rejected['error']['code'],'CONTEXT_CHANGED')
        self.assertEqual(self.status(token)[1]['result'],rejected)
        for change in ({'session_handle':[]},{'mutation_id':'x'*65},{'recovery_version':True},{'normalized_name':[]}):
            self.assertEqual(self.request('/characters',{**renewed,**change},token)[0],400)
        for operation in ('unknown',[],None):
            self.assertEqual(self.status(token,operation)[0],400)

if __name__=='__main__':unittest.main()
