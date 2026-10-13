"""Validate SDK export files locally; this does not test WeChat runtime/network."""
import argparse
import hashlib
import json
import re
from pathlib import Path


def inspect(root):
    root = Path(root)
    mini = root / 'minigame'
    project = json.loads((mini / 'project.config.json').read_text(encoding='utf-8-sig'))
    json.loads((mini / 'game.json').read_text(encoding='utf-8-sig'))
    if project.get('compileType') != 'game':
        raise ValueError('Not a WeChat game project')
    game = (mini / 'game.js').read_text(encoding='utf-8-sig')
    def field(name):
        match = re.search(r'\b' + name + r"\s*:\s*['\"]([^'\"]+)['\"]", game)
        if not match:
            raise ValueError('Missing SDK field: ' + name)
        return match.group(1)
    if not re.fullmatch(r'wx[0-9a-f]{16}', field('APPID')) or project.get('appid') != field('APPID'):
        raise ValueError('AppID mismatch')
    framework = mini / 'webgl.wasm.framework.unityweb.js'
    source = framework.read_text(encoding='utf-8-sig')
    for symbol in ('CR_WechatLogin', 'CR_RoomOpen', 'CR_RoomSend', 'CR_RoomClose'):
        if 'function _' + symbol + '(' not in source:
            raise ValueError('Missing linked bridge: ' + symbol)
    files = [mini / 'game.js', mini / 'game.json', mini / 'project.config.json', framework]
    for key, suffix in [('DATA_FILE_MD5', '.webgl.data.unityweb.bin.'),
                        ('CODE_FILE_MD5', '.webgl.wasm.code.unityweb.')]:
        identifier = field(key)
        if not re.fullmatch(r'[0-9a-f]{16,64}', identifier):
            raise ValueError('Invalid resource hash name')
        matches = list((root / 'webgl').glob(identifier + suffix + '*'))
        if len(matches) != 1 or matches[0].stat().st_size == 0:
            raise ValueError('Missing or ambiguous exported resource: ' + key)
        if key == 'DATA_FILE_MD5' and matches[0].suffix == '.txt':
            if matches[0].stat().st_size != int(field('DATA_FILE_SIZE')):
                raise ValueError('Uncompressed data size mismatch')
        files.append(matches[0])
    def digest(path):
        with path.open('rb') as stream:
            return hashlib.file_digest(stream, 'sha256').hexdigest()
    return {'export_files': 'passed', 'runtime': 'not_tested', 'cdn': field('DATA_CDN'),
            'files': [{'path': str(p.relative_to(root)), 'bytes': p.stat().st_size,
                       'sha256': digest(p)}
                      for p in files]}


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('export_root', type=Path)
    args = parser.parse_args()
    print(json.dumps(inspect(args.export_root), ensure_ascii=False, indent=2))
