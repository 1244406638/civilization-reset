param([string]$Python = 'python')
$ErrorActionPreference='Stop'
& $Python (Join-Path $PSScriptRoot '../../server/local/app.py')
