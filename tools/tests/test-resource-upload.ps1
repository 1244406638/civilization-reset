$ErrorActionPreference = 'Stop'
$repo = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$fixture = Join-Path $repo ('.artifacts/resource-upload-test-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path "$fixture/minigame", "$fixture/webgl" | Out-Null
$global:resourceUploadTestCopies = 0
function scp { $global:resourceUploadTestCopies++; $global:LASTEXITCODE = 0 }
function ssh { $global:LASTEXITCODE = 0 }
Set-Content "$fixture/minigame/game.js" "DATA_FILE_MD5: 'aaaaaaaaaaaaaaaa', CODE_FILE_MD5: 'bbbbbbbbbbbbbbbb'"
Set-Content "$fixture/webgl/bbbbbbbbbbbbbbbb.webgl.wasm.code.unityweb.wasm.br" 'fixture'
foreach ($extension in @('txt','br')) {
    $data = "$fixture/webgl/aaaaaaaaaaaaaaaa.webgl.data.unityweb.bin.$extension"
    Set-Content $data 'fixture'
    & "$repo/tools/deploy.ps1" -Action resource-upload -ServerHost 193.112.177.60 -ResourceBuildPath $fixture | Out-Null
    Remove-Item -LiteralPath $data
}
if ($global:resourceUploadTestCopies -ne 4) { throw 'Expected both export formats to upload two files' }
$failed = $false
try { & "$repo/tools/deploy.ps1" -Action resource-upload -ServerHost 193.112.177.60 -ResourceBuildPath $fixture }
catch { $failed = $_.Exception.Message -like '*Missing or ambiguous*' }
if (!$failed -or $global:resourceUploadTestCopies -ne 4) { throw 'Incomplete export must fail before network calls' }
foreach ($extension in @('txt','br')) { Set-Content "$fixture/webgl/aaaaaaaaaaaaaaaa.webgl.data.unityweb.bin.$extension" 'fixture' }
$failed = $false
try { & "$repo/tools/deploy.ps1" -Action resource-upload -ServerHost 193.112.177.60 -ResourceBuildPath $fixture }
catch { $failed = $_.Exception.Message -like '*Missing or ambiguous*' }
if (!$failed -or $global:resourceUploadTestCopies -ne 4) { throw 'Ambiguous export must fail before network calls' }
Write-Output 'PASS: txt, br, incomplete and ambiguous exports; all network commands mocked.'
