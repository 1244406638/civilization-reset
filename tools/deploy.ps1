param(
    [ValidateSet('package','deploy','source','push','resource-https','business-https','desktop-https','desktop-config','resource-upload','wechat-config')][string]$Action = 'package',
    [string]$ServerHost,
    [string]$ResourceBuildPath,
    [switch]$PushLogs,
    [string]$Python
)
$ErrorActionPreference = 'Stop'
if ($Action -eq 'wechat-config') { & (Join-Path $PSScriptRoot 'configure-wechat.ps1') -ServerHost $ServerHost; exit $LASTEXITCODE }
if ($Action -eq 'resource-upload') {
    if ($ServerHost -ne '193.112.177.60') { throw 'Unapproved resource host.' }
    $build = if ($ResourceBuildPath) { (Resolve-Path -LiteralPath $ResourceBuildPath).Path } else { Join-Path $PSScriptRoot '../client/Builds/WeChat' }
    $game = Get-Content -Raw (Join-Path $build 'minigame/game.js')
    $names = @()
    foreach ($pair in @(@('DATA_FILE_MD5','webgl.data.unityweb.bin'),@('CODE_FILE_MD5','webgl.wasm.code.unityweb.wasm'))) {
        $match = [regex]::Match($game, ($pair[0]+": '([a-f0-9]{16,32})'"))
        if (-not $match.Success) { throw 'Missing resource hash.' }
        $stem = $match.Groups[1].Value+'.'+$pair[1]
        $extensions = if ($pair[0] -eq 'DATA_FILE_MD5') { @('br','txt') } else { @('br') }
        $candidates = @($extensions | ForEach-Object { "$stem.$_" } | Where-Object { Test-Path -LiteralPath (Join-Path $build "webgl/$_") -PathType Leaf })
        if ($candidates.Count -ne 1) { throw 'Missing or ambiguous exported resource; use a clean build directory.' }
        if ((Get-Item -LiteralPath (Join-Path $build "webgl/$($candidates[0])")).Length -eq 0) { throw 'Empty resource.' }
        $names += $candidates[0]
    }
    foreach ($name in $names) {
        $file = Join-Path $build "webgl/$name"
        $hash = (Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash.ToLowerInvariant()
        scp $file "ubuntu@${ServerHost}:/home/ubuntu/$name.upload"
        if ($LASTEXITCODE -ne 0) { throw 'Resource upload failed.' }
        ssh -o BatchMode=yes "ubuntu@$ServerHost" "echo '$hash  /home/ubuntu/$name.upload' | sha256sum -c - && sudo install -m 644 /home/ubuntu/$name.upload /srv/civilization-reset-res/$name && rm /home/ubuntu/$name.upload"
        if ($LASTEXITCODE -ne 0) { throw 'Resource verification/install failed.' }
        Write-Output "$name SHA256=$hash"
    }
    return
}
if ($Action -in @('resource-https','business-https','desktop-https','desktop-config')) {
    if ($ServerHost -ne '193.112.177.60') { throw 'Resource setup is restricted to the approved host.' }
    $scriptName = if ($Action -eq 'desktop-config') { 'desktop-config.sh' } elseif ($Action -eq 'desktop-https') { 'desktop-https.sh' } elseif ($Action -eq 'business-https') { 'business-https.sh' } else { 'resource-https.sh' }
    $resourceScript = (Get-Content -Raw (Join-Path $PSScriptRoot $scriptName)).Replace("`r", '')
    $resourceEncoded = [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($resourceScript))
    ssh -o BatchMode=yes -o ConnectTimeout=10 "ubuntu@$ServerHost" "printf '%s' '$resourceEncoded' | base64 -d | bash -se"
    if ($LASTEXITCODE -ne 0) { throw 'Resource HTTPS setup failed; inspect remote status.' }
    return
}
if (-not $Python) {
    $bundled = Join-Path $env:USERPROFILE '.cache/codex-runtimes/codex-primary-runtime/dependencies/python/python.exe'
    if (Test-Path -LiteralPath $bundled) { $Python = $bundled }
    else { $Python = 'python' }
}
$arguments = @('-B', (Join-Path $PSScriptRoot 'deploy.py'), $Action)
if ($ServerHost) { $arguments += @('--host', $ServerHost) }
if ($PushLogs) { $arguments += '--push-logs' }
& $Python @arguments
if ($LASTEXITCODE -ne 0) { throw 'Deployment failed. See evidence.json and local step logs.' }
