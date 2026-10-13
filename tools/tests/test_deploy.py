import importlib.util
import json
from pathlib import Path
import subprocess
import tarfile
import tempfile
import unittest
from unittest.mock import patch

spec = importlib.util.spec_from_file_location('deploy', Path(__file__).parents[1] / 'deploy.py')
d = importlib.util.module_from_spec(spec)
spec.loader.exec_module(d)


class DeployTests(unittest.TestCase):
    def test_host_injection_rejected(self):
        for host in ['-oProxyCommand=x', 'host;id', 'user@host', 'host/path', 'a\nb']:
            with self.assertRaises(ValueError):
                d.target(host)
        self.assertEqual(d.target('example.test'), 'ubuntu@example.test')

    def test_package_allowlist_and_hash(self):
        with tempfile.TemporaryDirectory() as tmp, patch.object(d, 'ROOT', Path(tmp)):
            folder = Path(tmp) / 'server/local'
            folder.mkdir(parents=True)
            (folder / 'app.py').write_text('print(1)')
            (folder / 'test_api.py').write_text('print(2)')
            for name,relative in d.FILES.items():
                source=Path(tmp)/relative;source.parent.mkdir(parents=True,exist_ok=True)
                if not source.exists():source.write_text('')
            (folder / '.env').write_text('SECRET')
            p = d.Pipeline('package')
            with patch.object(p, 'run') as run:
                archive = p.package()
            self.assertEqual([call.args[0] for call in run.call_args_list], ['desktop-http-tests','desktop-account-tests','wechat-auth-tests','api-tests','result-inbox-tests','contribution-tests','settlement-tests','announcement-tests','settings-tests','feedback-tests','account-deletion-tests','account-notification-tests','wishes-tests','codex-stories-tests','cosmetics-tests','formal-world-tests'])
            with tarfile.open(archive) as tar:
                self.assertEqual(set(tar.getnames()), set(d.FILES))
                self.assertEqual(d.digest(tar.extractfile('app.py').read()), p.report['files']['app.py'])
            self.assertEqual(d.digest(archive.read_bytes()), p.report['archive_sha256'])

    def test_failed_tests_block_archive(self):
        with tempfile.TemporaryDirectory() as tmp, patch.object(d, 'ROOT', Path(tmp)):
            folder = Path(tmp) / 'server/local'
            folder.mkdir(parents=True)
            for relative in d.FILES.values():
                source=Path(tmp)/relative;source.parent.mkdir(parents=True,exist_ok=True);source.write_text('')
            p = d.Pipeline('package')
            with patch.object(p, 'run', side_effect=RuntimeError('test failed')):
                with self.assertRaises(RuntimeError):
                    p.package()
            self.assertFalse((p.out / 'package.tar.gz').exists())
            # Use a new pipeline because a failed stage directory is retained for evidence.
            second=d.Pipeline('package')
            with patch.object(second,'run',side_effect=[None,RuntimeError('inbox tests failed')]):
                with self.assertRaises(RuntimeError):second.package()
            self.assertFalse((second.out / 'package.tar.gz').exists())

    def test_failed_command_evidence(self):
        with tempfile.TemporaryDirectory() as tmp, patch.object(d, 'ROOT', Path(tmp)):
            p = d.Pipeline('deploy')
            with patch.object(d.subprocess, 'run', return_value=subprocess.CompletedProcess([], 7, '', 'failure')):
                with self.assertRaises(RuntimeError):
                    p.run('upload', ['scp'])
            report = json.loads((p.out / 'evidence.json').read_text())
            self.assertEqual(report['steps'][0]['exit_code'], 7)
            self.assertNotIn('failure', json.dumps(report))

    def test_remote_validation(self):
        with self.assertRaises(ValueError):
            d.remote_script('../../x', '0' * 64)
        script = d.remote_script('a' * 32, 'b' * 64)
        self.assertIn('flock -n 9', script)
        self.assertIn('previous-app.py', script)
        self.assertIn('sha256sum -c -', script)


if __name__ == '__main__':
    unittest.main()
