param([string]$ServerHost)
$ErrorActionPreference='Stop'
if($ServerHost -ne '193.112.177.60'){throw 'Unexpected configuration host'}
$asset=Join-Path $PSScriptRoot '../client/Assets/WX-WASM-SDK-V2/Editor/MiniGameConfig.asset'
$appIds=@([regex]::Matches([IO.File]::ReadAllText($asset),'wx[0-9a-f]{16}') | ForEach-Object {$_.Value} | Select-Object -Unique)
if($appIds.Count -ne 1){throw 'Expected one configured AppID'}
$script=@'
import json,os,pathlib,pwd
directory=pathlib.Path('/etc/civilization-reset')
if directory.is_symlink():raise RuntimeError('Unexpected config symlink')
directory.mkdir(mode=0o750,exist_ok=True)
user=pwd.getpwnam('ubuntu')
os.chown(directory,0,user.pw_gid);os.chmod(directory,0o750)
path=directory/'wechat-auth.json'
if not path.exists():
    value={'enabled':False,'appid':'APP_ID_VALUE','secret_file':str(directory/'wechat-appsecret'),'legal_approved':False,'agreement_versions':{}}
    fd=os.open(str(path),os.O_WRONLY|os.O_CREAT|os.O_EXCL,0o600)
    with os.fdopen(fd,'w') as output:json.dump(value,output)
    os.chown(path,user.pw_uid,user.pw_gid)
else:
    if path.is_symlink():raise RuntimeError('Unexpected config symlink')
    value=json.loads(path.read_text())
    if value.get('appid')!='APP_ID_VALUE':raise RuntimeError('Existing AppID differs')
drop=pathlib.Path('/etc/systemd/system/civilization-reset-test.service.d')
drop.mkdir(exist_ok=True)
target=drop/'wechat-config.conf'
content='[Service]'+chr(10)+'Environment=CR_WECHAT_AUTH_CONFIG=/etc/civilization-reset/wechat-auth.json'+chr(10)
if target.exists():
    if target.is_symlink() or target.read_text()!=content:raise RuntimeError('Existing drop-in differs')
else:
    with target.open('x') as output:output.write(content)
print(json.dumps({'configuration_prepared':True,'enabled':value.get('enabled') is True,'secret_present':(directory/'wechat-appsecret').is_file(),'legal_approved':value.get('legal_approved') is True}))
'@
$script=$script.Replace('APP_ID_VALUE',$appIds[0])
$encoded=[Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($script))
ssh -o BatchMode=yes -o StrictHostKeyChecking=yes -o ConnectTimeout=12 "ubuntu@$ServerHost" "printf '%s' '$encoded' | base64 -d | sudo -n python3 -"
if($LASTEXITCODE -ne 0){throw 'Configuration preparation failed'}
ssh -o BatchMode=yes -o StrictHostKeyChecking=yes "ubuntu@$ServerHost" 'sudo -n systemctl daemon-reload'
if($LASTEXITCODE -ne 0){throw 'systemd reload failed'}
