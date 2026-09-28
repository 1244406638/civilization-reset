param(
    [Parameter(Mandatory=$true)][string]$ServerHost,
    [string]$UserName = 'ubuntu'
)
$ErrorActionPreference = 'Stop'
$mutex = New-Object System.Threading.Mutex($false, 'Local\CivilizationResetCloudTunnel8787')
$owned = $false
try {
    try { $owned = $mutex.WaitOne(0) } catch [System.Threading.AbandonedMutexException] { $owned = $true }
    if (-not $owned) { exit 0 }
    $ssh = Join-Path $env:WINDIR 'System32\OpenSSH\ssh.exe'
    while ($true) {
        # An existing tunnel or local service owns this port: never terminate it.
        $listening = [System.Net.NetworkInformation.IPGlobalProperties]::GetIPGlobalProperties().GetActiveTcpListeners() |
            Where-Object Port -EQ 8787
        if (-not $listening) {
            try {
                $ErrorActionPreference = 'Continue'
                & $ssh -N -T -o BatchMode=yes -o StrictHostKeyChecking=yes -o ConnectTimeout=10 -o ExitOnForwardFailure=yes -o ServerAliveInterval=15 -o ServerAliveCountMax=3 -L 127.0.0.1:8787:127.0.0.1:8787 "$UserName@$ServerHost" 2>$null
            } catch {
                # Network unavailable at sign-in: retry without prompting.
            } finally { $ErrorActionPreference = 'Stop' }
        }
        Start-Sleep -Seconds 10
    }
} finally {
    if ($owned) { $mutex.ReleaseMutex() }
    $mutex.Dispose()
}
