import json
import os
import tempfile
import threading
import unittest
from pathlib import Path
from unittest.mock import patch
from urllib.request import Request, urlopen
from urllib.error import HTTPError
from app import LocalServer


class DesktopHttpTests(unittest.TestCase):
    def test_register_login_refresh_and_wrong_password(self):
        self.exercise(False)

    def test_open_registration_login_refresh(self):
        self.exercise(True)

    def exercise(self, opened):
        with tempfile.TemporaryDirectory() as folder:
            with patch.dict(os.environ, {'CR_DESKTOP_ACCOUNTS_DB': str(Path(folder)/'accounts.db'),'CR_DESKTOP_OPEN_REGISTRATION':'1' if opened else '0'}):
                server = LocalServer(('127.0.0.1', 0), str(Path(folder)/'state.db'))
            thread = threading.Thread(target=server.serve_forever, daemon=True)
            thread.start()
            def post(path, data):
                req=Request('http://127.0.0.1:'+str(server.server_port)+path, data=json.dumps(data).encode(), headers={'Content-Type':'application/json'})
                try:
                    with urlopen(req, timeout=10) as response:return response.status,json.load(response)
                except HTTPError as error:
                    with error:return error.code,json.load(error)
            try:
                payload={'username':'Friend_A','password':'long-password','invite_code':server.desktop_accounts.invite(),'agreement_version':'desktop-private-v1'}
                if opened:payload.pop('invite_code')
                status, first=post('/v1/auth/desktop/register',payload)
                self.assertEqual(status,200,first)
                status, second=post('/v1/auth/desktop/login',payload)
                self.assertEqual(status,200,second)
                self.assertEqual(first['data']['account_id'],second['data']['account_id'])
                self.assertEqual(post('/v1/auth/refresh',{'refresh_token':first['data']['refresh_token']})[0],401)
                self.assertEqual(post('/v1/auth/refresh',{'refresh_token':second['data']['refresh_token']})[0],200)
                payload['password']='wrong-password'
                self.assertEqual(post('/v1/auth/desktop/login',payload)[1]['code'],'INVALID_CREDENTIALS')
            finally:
                server.shutdown();thread.join();server.server_close()


if __name__=='__main__':unittest.main()
