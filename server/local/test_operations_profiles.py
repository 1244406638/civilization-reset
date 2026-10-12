import json
import sqlite3
import unittest
import threading
import urllib.request
import urllib.error
from http.server import HTTPServer
from operations_server import Handler
from operations import Operations,Fault
from test_operations import config
from formal_world import FormalWorldStore


class ProfileQueries(unittest.TestCase):
    def setUp(self):
        self.game=sqlite3.connect(':memory:',check_same_thread=False)
        self.admin=sqlite3.connect(':memory:',check_same_thread=False)
        self.store=FormalWorldStore(self.game,{'s1':'world1','s2':'world2'})
        for server,player in [('s1','p1'),('s2','p2')]:
            self.store.provision('private-account',server,player,{'display_name':'同名玩家','private_note':'not-for-support'})
        self.ops=Operations(self.admin,config(),self.game)
        self.actor=self.ops.authenticate('support'*40)

    def tearDown(self):self.game.close();self.admin.close()

    def read(self,path='accounts/private-account/profiles'):
        return self.ops.read(self.actor,'/internal/v1/'+path)

    def test_projection_worlds_readonly_and_audit(self):
        before=self.game.total_changes
        self.game.execute('PRAGMA query_only=ON')
        data=self.read()
        self.assertEqual([e['player_id'] for e in data['entries']],['p1','p2'])
        self.assertEqual(self.read('players/p2/profile')['entries'],[data['entries'][1]])
        self.assertFalse(data['truncated'])
        self.assertEqual(before,self.game.total_changes)
        audit=list(self.admin.execute('SELECT body FROM ops_audit'))
        self.assertEqual(len(audit),2)
        for hidden in ('private-account','private_note','not-for-support'):
            self.assertNotIn(hidden,json.dumps([data,audit]))

    def test_missing_permissions_and_corruption(self):
        for path in ('accounts/unknown/profiles','accounts/private/profiles','players/unknown/profile','accounts/private-account/profile'):
            with self.assertRaises(Fault) as c:self.read(path)
            self.assertEqual(c.exception.status,404)
        for role in ('editor','reviewer','publisher','operations','auditor'):
            with self.assertRaises(Fault) as c:self.ops.read(self.ops.authenticate(role*40),'/internal/v1/players/p1/profile')
            self.assertEqual(c.exception.status,403)
        self.game.execute("UPDATE fw_profiles SET body='[]'");self.game.commit()
        with self.assertRaises(Fault) as c:self.read()
        self.assertEqual(c.exception.status,503)
        self.ops.game_db=None
        with self.assertRaises(Fault) as c:self.read()
        self.assertEqual(c.exception.status,503)

    def test_limit_and_failed_audit(self):
        for i in range(101):
            self.game.execute('INSERT INTO fw_profiles VALUES(?,?,?,?,?)',('many',f'w{i:03}',f'x{i}',1,'{"display_name":"测试"}'))
        self.game.commit()
        data=self.read('accounts/many/profiles')
        self.assertTrue(data['truncated']);self.assertEqual(len(data['entries']),100)
        self.assertEqual(data['entries'][0]['world_id'],'w000')
        before=self.game.total_changes
        self.admin.execute("CREATE TRIGGER fail BEFORE INSERT ON ops_audit BEGIN SELECT RAISE(ABORT,'test'); END")
        with self.assertRaises(sqlite3.Error):self.read()
        self.assertEqual(before,self.game.total_changes)

    def test_http(self):
        server=HTTPServer(('127.0.0.1',0),Handler);server.operations=self.ops
        thread=threading.Thread(target=server.serve_forever,daemon=True);thread.start()
        opener=urllib.request.build_opener(urllib.request.ProxyHandler({}))
        base=f'http://127.0.0.1:{server.server_port}/internal/v1/'
        headers={'Authorization':'Bearer '+'support'*40}
        try:
            with opener.open(urllib.request.Request(base+'accounts/private-account/profiles',headers=headers)) as response:
                self.assertEqual(len(json.load(response)['data']['entries']),2)
            for path,code in [('players/p1/profile?all=1',400),('accounts/%27/profiles',404)]:
                with self.assertRaises(urllib.error.HTTPError) as c:opener.open(urllib.request.Request(base+path,headers=headers))
                self.assertEqual(c.exception.code,code)
        finally:server.shutdown();thread.join();server.server_close()


if __name__=='__main__':unittest.main()
