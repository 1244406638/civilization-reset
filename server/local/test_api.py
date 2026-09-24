import json
import threading
import unittest
from urllib.request import Request, urlopen
from urllib.error import HTTPError
from app import LocalServer

class ApiTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.server=LocalServer(('127.0.0.1',0))
        cls.thread=threading.Thread(target=cls.server.serve_forever,daemon=True)
        cls.thread.start()
        cls.base='http://127.0.0.1:'+str(cls.server.server_port)
    @classmethod
    def tearDownClass(cls):
        cls.server.shutdown();cls.server.server_close();cls.thread.join()
    def request(self,path,data=None,token=None):
        request=Request(self.base+path,data=json.dumps(data).encode() if data is not None else None)
        if token:request.add_header('Authorization','Bearer '+token)
        try:
            with urlopen(request,timeout=2) as response:return response.status,json.load(response)
        except HTTPError as e:return e.code,json.load(e)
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
    def test_policy_is_not_production(self):
        self.assertFalse(self.request('/policies')[1]['allow_publish'])
        self.assertEqual(self.request('/unknown')[0],404)
if __name__=='__main__':unittest.main()
