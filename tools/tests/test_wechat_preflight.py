import importlib.util
import json
import base64
import copy
from pathlib import Path
from unittest.mock import patch
import unittest
spec = importlib.util.spec_from_file_location('preflight', Path(__file__).parents[1] / 'wechat_preflight.py')
p = importlib.util.module_from_spec(spec)
spec.loader.exec_module(p)

class EndpointTests(unittest.TestCase):
    def test_formal_configuration_cannot_pass_with_development_defaults(self):
        root = Path('/fixture')
        files = {}
        def put(name, value): files[root / ('client/Assets/Resources/' + name + '.json')] = json.dumps(value)
        with patch.object(Path, 'exists', lambda path: path in files), patch.object(Path, 'read_text', lambda path, **kwargs: files[path]), patch.object(Path, 'rglob', lambda path, pattern: []):
            def statuses(): return {c['check']: c['status'] for c in p.inspect(root)['checks']}
            self.assertEqual(statuses()['signed_content'], 'blocked')
            put('BootstrapConfig', {'channel': 'development', 'client_build': 1, 'protocol_version': 'local-test-v0'})
            self.assertEqual(statuses()['wechat_channel'], 'blocked')
            put('WechatBootstrapConfig', {'channel': 'wechat', 'client_build': 1, 'protocol_version': 'local-test-v0'})
            put('ServiceEndpoint', {'player_base_url': 'https://api.example.com'})
            trust = {'client_build': 1, 'protocol_version': 'local-test-v0', 'rules_version': 'r1',
                     'allowed_origins': ['https://api.example.com'], 'keys': [{'key_id': 'test',
                     'modulus': base64.b64encode(bytes([128]) + bytes(255)).decode(), 'exponent': 'AQAB'}]}
            put('ContentConfig', {'enabled': True, 'trust': trust})
            self.assertEqual(statuses()['wechat_channel'], 'ready')
            self.assertEqual(statuses()['signed_content'], 'ready')
            for field, bad in [('client_build', 2), ('protocol_version', 'other'), ('rules_version', ''),
                               ('keys', []), ('keys', [None]), ('keys', [trust['keys'][0]] * 2),
                               ('allowed_origins', ['http://127.0.0.1']), ('allowed_origins', ['https://different.example.com']),
                               ('allow_editor_loopback', True)]:
                with self.subTest(field=field, bad=bad):
                    broken = copy.deepcopy(trust); broken[field] = bad
                    put('ContentConfig', {'enabled': True, 'trust': broken})
                    self.assertEqual(statuses()['signed_content'], 'blocked')
            for name in ['ContentConfig', 'WechatBootstrapConfig']:
                files[root / ('client/Assets/Resources/' + name + '.json')] = 'bad json'
            self.assertEqual(statuses()['signed_content'], 'blocked')
            self.assertEqual(statuses()['wechat_channel'], 'blocked')

    def test_validation(self):
        self.assertTrue(p.valid_player_origin('https://api.example.com/'))
        for value in [None, '', ' http://localhost', 'http://api.example.com', 'https://localhost', 'https://127.1', 'https://[::1]', 'https://0.0.0.0', 'https://[::]', 'https://x:y@api.example.com', 'https://api.example.com/path', 'https://api.example.com/path/..', 'https://api.example.com?', 'https://api.example.com#', 'https://api.example.com:0', 'https://api.example.com\\evil']:
            with self.subTest(value=value): self.assertFalse(p.valid_player_origin(value))
    def test_report_requires_config_and_detects_bypass(self):
        root = Path('/fixture')
        config = root/'client/Assets/Resources/ServiceEndpoint.json'
        source = root/'client/Assets/Game/UI/Bypass.cs'
        files = {}
        # In-memory filesystem: checks production parsing and source scanning without OS temp ACLs.
        with patch.object(Path, 'exists', lambda path: path in files), patch.object(Path, 'read_text', lambda path, **kwargs: files[path]), patch.object(Path, 'rglob', lambda path, pattern: [source] if source in files else []):
            def status(): return next(c['status'] for c in p.inspect(root)['checks'] if c['check']=='device_endpoint')
            self.assertEqual(status(), 'blocked')
            for text in ['broken', '[]', '{"player_base_url":""}']:
                files[config] = text
                self.assertEqual(status(), 'blocked')
            files[config] = json.dumps({'player_base_url':'https://api.example.com'})
            self.assertEqual(status(), 'ready')
            files[source] = 'http://127.0.0.1:8787'
            self.assertEqual(status(), 'blocked')
            self.assertNotIn('api.example.com', json.dumps(p.inspect(root)))

if __name__=='__main__': unittest.main()
