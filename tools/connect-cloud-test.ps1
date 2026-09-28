param(
    [Parameter(Mandatory=$true)][string]$ServerHost,
    [string]$UserName = 'ubuntu'
)
$ErrorActionPreference = 'Stop'
if (Get-NetTCPConnection -State Listen -LocalPort 8787 -ErrorAction SilentlyContinue) {
    throw '端口 8787 已占用。请先确认并关闭旧本地测试服务或使用现有隧道。'
}
& ssh -N -T -o ExitOnForwardFailure=yes -o ServerAliveInterval=30 -o ServerAliveCountMax=3 -L 127.0.0.1:8787:127.0.0.1:8787 "$UserName@$ServerHost"
if ($LASTEXITCODE -ne 0) { throw 'SSH 隧道已退出，请检查连接信息。' }
