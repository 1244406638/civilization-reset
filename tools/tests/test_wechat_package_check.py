import importlib.util
import json
from pathlib import Path
import tempfile
import unittest

spec = importlib.util.spec_from_file_location('package_check', Path(__file__).parents[1] / 'wechat_package_check.py')
check = importlib.util.module_from_spec(spec)
spec.loader.exec_module(check)


class ExportTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name)
        mini = self.root / 'minigame'
        mini.mkdir()
        (self.root / 'webgl').mkdir()
        (mini / 'project.config.json').write_text(json.dumps({'compileType': 'game', 'appid': 'wx0123456789abcdef'}))
        (mini / 'game.json').write_text('{}')
        (mini / 'game.js').write_text("APPID:'wx0123456789abcdef', DATA_FILE_MD5:'aaaaaaaaaaaaaaaa', CODE_FILE_MD5:'bbbbbbbbbbbbbbbb', DATA_FILE_SIZE:'3', DATA_CDN:'https://example.com'")
        (mini / 'webgl.wasm.framework.unityweb.js').write_text('\n'.join('function _' + s + '(){}' for s in ('CR_WechatLogin', 'CR_RoomOpen', 'CR_RoomSend', 'CR_RoomClose')))
        self.data = self.root / 'webgl/aaaaaaaaaaaaaaaa.webgl.data.unityweb.bin.txt'
        self.data.write_bytes(b'abc')
        (self.root / 'webgl/bbbbbbbbbbbbbbbb.webgl.wasm.code.unityweb.wasm.br').write_bytes(b'wasm-fixture')

    def test_complete_export_does_not_claim_runtime(self):
        self.assertEqual(check.inspect(self.root)['runtime'], 'not_tested')

    def test_missing_referenced_data_rejected(self):
        self.data.unlink()
        with self.assertRaisesRegex(ValueError, 'Missing or ambiguous'):
            check.inspect(self.root)

    def test_truncated_data_rejected(self):
        self.data.write_bytes(b'a')
        with self.assertRaisesRegex(ValueError, 'size mismatch'):
            check.inspect(self.root)

    def test_missing_bridge_rejected(self):
        (self.root / 'minigame/webgl.wasm.framework.unityweb.js').write_text('')
        with self.assertRaisesRegex(ValueError, 'Missing linked bridge'):
            check.inspect(self.root)


if __name__ == '__main__':
    unittest.main()
