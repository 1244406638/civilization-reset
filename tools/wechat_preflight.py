"""Read-only project readiness check; never prints platform identifiers or secrets."""
import json
import base64
import re
import ipaddress
import socket
from urllib.parse import urlsplit
from pathlib import Path
from datetime import datetime, timezone



def valid_player_origin(value):
    if not isinstance(value, str) or not re.fullmatch(r'https://[^/?#\\%]+/?', value, re.IGNORECASE):
        return False
    if any(c.isspace() or ord(c) < 32 for c in value):
        return False
    try:
        uri = urlsplit(value)
        if not uri.hostname or uri.username is not None or uri.password is not None:
            return False
        if uri.port is not None and not 1 <= uri.port <= 65535:
            return False
        host = uri.hostname.lower().rstrip('.')
        if host == 'localhost':
            return False
        try:
            address = ipaddress.ip_address(host)
        except ValueError:
            try:
                address = ipaddress.IPv4Address(socket.inet_aton(host))
            except OSError:
                address = None
        return not (address and (address.is_loopback or address.is_unspecified))
    except (ValueError, TypeError):
        return False


def inspect(root):
    def read(relative):
        p = root / relative
        return p.read_text(encoding='utf-8-sig') if p.exists() else ''
    def config(relative):
        try:
            value = json.loads(read(relative) or '{}')
            return value if isinstance(value, dict) else {}
        except ValueError:
            return {}
    checks = []
    def add(name, passed, reason):
        checks.append({'check': name, 'status': 'ready' if passed else 'blocked', 'reason': reason})
    profile = read('client/Assets/Settings/Build Profiles/New WeChat Profile.asset')
    # Spaces only: do not let \s consume the following YAML line.
    appid = re.search(r'^ *Appid: *([^\r\n]*)', profile, re.MULTILINE)
    add('wechat_appid', bool(appid and re.fullmatch(r'wx[0-9a-fA-F]{16}', appid.group(1).strip())),
        'A real WeChat game AppID is required; its value is not included in this report.')
    manifest = config('client/Packages/manifest.json')
    add('sdk_dependency', 'com.qq.weixin.minigame' in manifest.get('dependencies', {}),
        'Check the installed, locked SDK; no dependency changes are performed.')
    loopbacks = []
    for path in sorted((root / 'client/Assets/Game').rglob('*.cs')):
        if 'http://127.0.0.1:8787' in path.read_text(encoding='utf-8-sig'):
            loopbacks.append(path.relative_to(root).as_posix())
    try:
        endpoint = json.loads(read('client/Assets/Resources/ServiceEndpoint.json') or '{}')
        candidate = endpoint.get('player_base_url') if isinstance(endpoint, dict) else None
    except (ValueError, TypeError):
        candidate = None
    add('device_endpoint', valid_player_origin(candidate) and not loopbacks,
        'Requires a non-loopback HTTPS player origin and no hardcoded loopback bypass; reachability, ownership and WeChat allowlist require separate verification.')
    # Presence is a wiring check, not proof of successful platform authentication.
    login = read('client/Assets/Game/UI/LoginPage.cs')
    add('player_login', 'AddComponent<WechatLoginPage>' in login
        and bool(read('client/Assets/Game/UI/WechatLoginPage.cs'))
        and 'CR_WechatLogin' in read('client/Assets/Plugins/WebGL/WechatLogin.jslib'),
        'Platform login wiring only; approved server policies and actual wx.login still require runtime verification.')
    bootstrap = config('client/Assets/Resources/WechatBootstrapConfig.json')
    add('wechat_channel', bootstrap.get('channel') in ('wechat', 'wechat-minigame')
        and type(bootstrap.get('client_build')) is int and bootstrap['client_build'] > 0
        and bool(bootstrap.get('protocol_version')),
        'A WeChat bootstrap channel is required; a development channel cannot validate formal login.')
    content = config('client/Assets/Resources/ContentConfig.json')
    trust = content.get('trust') if isinstance(content.get('trust'), dict) else {}
    keys = trust.get('keys')
    def valid_key(key):
        try:
            if not isinstance(key, dict) or not re.fullmatch(r'[A-Za-z0-9_-]+', key.get('key_id', '')):
                return False
            modulus = base64.b64decode(key.get('modulus', ''), validate=True)
            exponent = base64.b64decode(key.get('exponent', ''), validate=True)
            return 2048 <= int.from_bytes(modulus, 'big').bit_length() <= 8192 and 3 <= int.from_bytes(exponent, 'big') <= 0xffffffff and int.from_bytes(exponent, 'big') % 2 == 1
        except (ValueError, TypeError):
            return False
    origins = trust.get('allowed_origins')
    add('signed_content', content.get('enabled') is True
        and isinstance(keys, list) and bool(keys) and all(valid_key(key) for key in keys)
        and len({key['key_id'] for key in keys}) == len(keys)
        and isinstance(origins, list) and bool(origins) and all(valid_player_origin(origin) for origin in origins)
        and isinstance(candidate, str) and candidate.rstrip('/') in [origin.rstrip('/') for origin in (origins or []) if isinstance(origin, str)]
        and type(trust.get('client_build')) is int and trust['client_build'] == bootstrap.get('client_build')
        and bool(trust.get('protocol_version')) and trust['protocol_version'] == bootstrap.get('protocol_version')
        and bool(trust.get('rules_version')) and trust.get('allow_editor_loopback') is not True,
        'Requires packaged RSA public keys, trusted HTTPS manifest origin and matching build/protocol; signatures, downloads and platform cache must still be tested.')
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
