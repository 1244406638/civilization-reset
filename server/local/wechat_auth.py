"""Server-only WeChat adapter. Never log upstream URLs, payloads or secrets."""
import hashlib
import json
import os
import re
from pathlib import Path
from urllib.parse import urlencode
from urllib.request import build_opener, HTTPSHandler, HTTPRedirectHandler, ProxyHandler


class AuthError(Exception):
    def __init__(self, code, status=503):
        super().__init__(code)
        self.code, self.status = code, status


class NoRedirect(HTTPRedirectHandler):
    def redirect_request(self, *args, **kwargs):
        return None


def configuration():
    filename = os.environ.get('CR_WECHAT_AUTH_CONFIG')
    if not filename:
        raise AuthError('PLATFORM_AUTH_UNAVAILABLE')
    try:
        path = Path(filename)
        if path.is_symlink() or path.stat().st_size > 16384:
            raise ValueError()
        value = json.loads(path.read_text(encoding='utf-8'))
        if value.get('enabled') is not True:
            raise AuthError('PLATFORM_AUTH_UNAVAILABLE')
        if not re.fullmatch(r'wx[0-9a-f]{16}', value['appid']):
            raise ValueError()
        versions = value['agreement_versions']
        if value.get('legal_approved') is not True or not isinstance(versions, dict) or set(versions) != {'terms','privacy'}:
            raise ValueError()
        if any(not isinstance(v,str) or not re.fullmatch(r'[A-Za-z0-9_.-]{1,128}',v) for v in versions.values()):
            raise ValueError()
        documents=value.get('documents')
        if not isinstance(documents,dict) or set(documents)!={'terms','privacy'}:raise ValueError()
        texts={}
        for kind,filename in documents.items():
            document=Path(filename)
            if not document.is_absolute() or document.is_symlink():raise ValueError()
            with document.open('rb') as source:raw=source.read(65537)
            if len(raw)>65536:raise ValueError()
            text=raw.decode('utf-8')
            if not text.strip() or '\x00' in text:raise ValueError()
            texts[kind]=text
        value['policy_texts']=texts
        secret = Path(value['secret_file'])
        if not secret.is_absolute() or secret.is_symlink() or secret.stat().st_size > 256:
            raise ValueError()
        if os.name != 'nt' and secret.stat().st_mode & 0o077:
            raise ValueError()
        value['secret'] = secret.read_text(encoding='utf-8').strip()
        if not re.fullmatch(r'[A-Za-z0-9]{16,128}', value['secret']):
            raise ValueError()
        return value
    except AuthError:
        raise
    except (OSError, ValueError, KeyError, TypeError, AttributeError):
        raise AuthError('PLATFORM_AUTH_CONFIG_INVALID') from None


def exchange(config, code):
    if not isinstance(code,str) or not 1 <= len(code) <= 512 or any(c.isspace() or ord(c)<32 for c in code):
        raise AuthError('PLATFORM_CODE_INVALID',401)
    query = urlencode(dict(appid=config['appid'], secret=config['secret'], js_code=code, grant_type='authorization_code'))
    try:
        # Do not send app credentials through inherited proxy settings.
        opener=build_opener(ProxyHandler({}),HTTPSHandler(),NoRedirect())
        with opener.open('https://api.weixin.qq.com/sns/jscode2session?'+query, timeout=8) as response:
            raw=response.read(16385)
            if response.status != 200 or len(raw)>16384:
                raise ValueError()
        data=json.loads(raw)
        if not isinstance(data,dict):raise ValueError()
    except Exception:
        raise AuthError('PLATFORM_AUTH_UPSTREAM_UNAVAILABLE') from None
    error=data.get('errcode',0)
    if error in (40029,40163):raise AuthError('PLATFORM_CODE_INVALID',401)
    if error != 0:raise AuthError('PLATFORM_AUTH_UPSTREAM_UNAVAILABLE')
    openid=data.get('openid')
    if not isinstance(openid,str) or not re.fullmatch(r'[A-Za-z0-9_-]{1,128}',openid) or not isinstance(data.get('session_key'),str) or not data['session_key']:
        raise AuthError('PLATFORM_AUTH_UPSTREAM_UNAVAILABLE')
    return 'wx-'+hashlib.sha256((config['appid']+'\0'+openid).encode()).hexdigest()

def public_policies():
    value=configuration()
    return {'agreement_versions':value['agreement_versions'],**value['policy_texts']}
