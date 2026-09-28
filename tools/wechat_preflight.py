"""Read-only project readiness check; never prints platform identifiers or secrets."""
import json
import re
from pathlib import Path
from datetime import datetime, timezone


def inspect(root):
    def read(relative):
        p = root / relative
        return p.read_text(encoding='utf-8-sig') if p.exists() else ''
    checks = []
    def add(name, passed, reason):
        checks.append({'check': name, 'status': 'ready' if passed else 'blocked', 'reason': reason})
    profile = read('client/Assets/Settings/Build Profiles/New WeChat Profile.asset')
    # Spaces only: do not let \s consume the following YAML line.
    appid = re.search(r'^ *Appid: *([^\r\n]*)', profile, re.MULTILINE)
    add('wechat_appid', bool(appid and re.fullmatch(r'wx[0-9a-fA-F]{16}', appid.group(1).strip())),
        'A real WeChat game AppID is required; its value is not included in this report.')
    manifest = json.loads(read('client/Packages/manifest.json') or '{}')
    add('sdk_dependency', 'com.qq.weixin.minigame' in manifest.get('dependencies', {}),
        'Check the installed, locked SDK; no dependency changes are performed.')
    loopbacks = []
    for path in sorted((root / 'client/Assets/Game').rglob('*.cs')):
        if 'http://127.0.0.1:8787' in path.read_text(encoding='utf-8-sig'):
            loopbacks.append(path.relative_to(root).as_posix())
    add('device_endpoint', not loopbacks, 'Loopback endpoints require replacement by an approved device-accessible service configuration.')
    login = read('client/Assets/Game/UI/LoginPage.cs')
    add('player_login', '正式协议尚未配置' not in login and bool(login),
        'Current player login is a placeholder; editor-only development login does not validate WeChat authentication.')
    settings = read('client/ProjectSettings/EditorBuildSettings.asset')
    scenes = re.findall(r'- enabled: 1\s+path: (Assets/Scenes/[^\r\n]+)', settings)
    add('boot_scene', bool(scenes) and scenes[0] == 'Assets/Scenes/UI01_Boot.scene',
        'Review the boot-to-login scene route before validating UI05 on a phone.')
    return {'created_utc': datetime.now(timezone.utc).isoformat(), 'status': 'blocked' if any(c['status']=='blocked' for c in checks) else 'ready_for_review',
            'build_executed': False, 'device_test_executed': False, 'checks': checks,
            'loopback_source_files': loopbacks, 'configured_scenes': scenes}


if __name__ == '__main__':
    root = Path(__file__).resolve().parent.parent
    report = inspect(root)
    output = root / '.artifacts/wechat-preflight.json'
    output.parent.mkdir(exist_ok=True)
    output.write_text(json.dumps(report, ensure_ascii=False, indent=2)+'\n', encoding='utf-8')
    for check in report['checks']:
        print(check['status'] + ': ' + check['check'])
    print('Report: ' + str(output))
    raise SystemExit(2 if report['status']=='blocked' else 0)
