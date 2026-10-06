import importlib.util
import json
from pathlib import Path
from unittest.mock import patch
import unittest
spec = importlib.util.spec_from_file_location('preflight', Path(__file__).parents[1] / 'wechat_preflight.py')
p = importlib.util.module_from_spec(spec)
spec.loader.exec_module(p)

class EndpointTests(unittest.TestCase):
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
