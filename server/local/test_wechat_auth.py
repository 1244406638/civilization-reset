import json
import os
import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch, MagicMock
from wechat_auth import configuration,exchange,AuthError,NoRedirect,public_policies

class WechatTests(unittest.TestCase):
    def test_config_disabled_missing_and_permissions(self):
        with patch.dict(os.environ,{'CR_WECHAT_AUTH_CONFIG':''}):
            with self.assertRaisesRegex(AuthError,'UNAVAILABLE'):configuration()
        with tempfile.TemporaryDirectory() as folder:
            root=Path(folder);p=root/'config.json';secret=root/'secret';secret.write_text('a'*32);secret.chmod(0o600)
            (root/'terms').write_text('Terms fixture');(root/'privacy').write_text('Privacy fixture')
            value=dict(documents={'terms':str(root/'terms'),'privacy':str(root/'privacy')},enabled=False,appid='wx'+'1'*16,secret_file=str(secret),legal_approved=True,agreement_versions={'terms':'v1','privacy':'v1'})
            with patch.dict(os.environ,{'CR_WECHAT_AUTH_CONFIG':str(p)}):
                p.write_text(json.dumps(value))
                with self.assertRaisesRegex(AuthError,'UNAVAILABLE'):configuration()
                value['enabled']=True;p.write_text(json.dumps(value));self.assertEqual(configuration()['appid'],value['appid'])
                value['legal_approved']=False;p.write_text(json.dumps(value))
                with self.assertRaisesRegex(AuthError,'CONFIG_INVALID'):configuration()
    def test_exchange_fixed_origin_bounded_and_private(self):
        config={'appid':'wx'+'1'*16,'secret':'a'*32}
        with patch('wechat_auth.build_opener') as factory:
            response=MagicMock();response.status=200;response.read.return_value=b'{"openid":"user1","session_key":"sensitive"}'
            factory.return_value.open.return_value.__enter__.return_value=response
            account=exchange(config,'code');self.assertTrue(account.startswith('wx-'));self.assertNotIn('user1',account)
            self.assertEqual(factory.return_value.open.call_args.kwargs,{'timeout':8});response.read.assert_called_once_with(16385)
            self.assertTrue(factory.return_value.open.call_args.args[0].startswith('https://api.weixin.qq.com/sns/jscode2session?'))
            response.read.return_value=b'{"errcode":40029,"errmsg":"sensitive"}'
            with self.assertRaisesRegex(AuthError,'PLATFORM_CODE_INVALID'):exchange(config,'code')
            response.read.return_value=b'x'*16385
            with self.assertRaisesRegex(AuthError,'UPSTREAM_UNAVAILABLE'):exchange(config,'code')
            factory.return_value.open.side_effect=OSError('secret-url')
            with self.assertRaisesRegex(AuthError,'^PLATFORM_AUTH_UPSTREAM_UNAVAILABLE$'):exchange(config,'code')
        self.assertIsNone(NoRedirect().redirect_request(None,None,None,None,None,None))
    def test_public_policies_whitelist_and_incomplete_rejected(self):
        with tempfile.TemporaryDirectory() as folder:
            root=Path(folder);secret=root/'secret';secret.write_text('a'*32);secret.chmod(0o600)
            terms=root/'terms';terms.write_text('Reviewed test terms');privacy=root/'privacy';privacy.write_text('Reviewed test privacy')
            value={'enabled':True,'appid':'wx'+'1'*16,'secret_file':str(secret),'legal_approved':True,'agreement_versions':{'terms':'v1','privacy':'v1'},'documents':{'terms':str(terms),'privacy':str(privacy)}}
            config=root/'config';config.write_text(json.dumps(value))
            with patch.dict(os.environ,{'CR_WECHAT_AUTH_CONFIG':str(config)}):
                public=public_policies();self.assertEqual(set(public),{'agreement_versions','terms','privacy'})
                self.assertEqual(public['terms'],'Reviewed test terms')
                for content in ['', 'x'*65537]:
                    privacy.write_text(content)
                    with self.assertRaisesRegex(AuthError,'CONFIG_INVALID'):public_policies()
                privacy.unlink()
                with self.assertRaisesRegex(AuthError,'CONFIG_INVALID'):configuration()

    def test_bad_codes(self):
        for code in [None,'','a b','x'*513,{},'a\n']:
            with self.assertRaisesRegex(AuthError,'PLATFORM_CODE_INVALID'):exchange({},code)

if __name__=='__main__':unittest.main()
