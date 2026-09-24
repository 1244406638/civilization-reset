param([string]$EditorData = 'C:/Program Files/Tuanjie/Hub/Editor/2022.3.62t16/Editor/Data')
$ErrorActionPreference = 'Stop'
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$testOutput = Join-Path ([System.IO.Path]::GetTempPath()) ('civilization-tests-' + [guid]::NewGuid().ToString('N') + '.exe')
$mono = Join-Path $EditorData 'MonoBleedingEdge/bin/mono.exe'
$compiler = Join-Path $EditorData 'MonoBleedingEdge/lib/mono/4.5/csc.exe'
& $mono $compiler /nologo "/out:$testOutput" (Join-Path $repoRoot 'client/Assets/Game/Core/LocalRound.cs') (Join-Path $PSScriptRoot 'LocalRoundTests.cs')
if ($LASTEXITCODE -ne 0) { throw 'Test compilation failed' }
& $mono $testOutput
if ($LASTEXITCODE -ne 0) { throw 'Local round tests failed' }
