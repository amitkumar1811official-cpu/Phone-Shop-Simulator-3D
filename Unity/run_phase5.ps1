# Phase 5 - batchmode runner (installs + tests home sleep/computer, upgrades, day/night, weather, audio).
#   powershell -ExecutionPolicy Bypass -File Unity\run_phase5.ps1 -Step setup
#   powershell -ExecutionPolicy Bypass -File Unity\run_phase5.ps1 -Step test
# NOTE: Game.unity must already contain Phase 2 + Phase 3 + Phase 4 (Phase2Setup -> Phase3Setup -> Phase4Setup -> Phase5Setup).
param([Parameter(Mandatory = $true)][ValidateSet("setup", "test")] [string]$Step)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$proj = Join-Path $PSScriptRoot "PhoneShopSimulator"
$unityVer = "6000.7.0f1"
$unity = $env:UNITY_EXE
if (-not $unity) {
    $candidates = @(
        (Join-Path $env:USERPROFILE "UnityEditors\$unityVer\Editor\Unity.exe"),
        "C:\Program Files\Unity\Hub\Editor\$unityVer\Editor\Unity.exe",
        (Join-Path $env:LOCALAPPDATA "Unity\Hub\Editor\$unityVer\Editor\Unity.exe")
    )
    $unity = $candidates | Where-Object { Test-Path $_ } | Select-Object -First 1
}
if (-not $unity -or -not (Test-Path $unity)) { throw "Unity $unityVer not found. Install Unity $unityVer or set UNITY_EXE to your Unity.exe path." }
$log = Join-Path $root "Blender\exports\unity_phase5_$Step.log"
if (Test-Path $log) { Remove-Item $log -Force -ErrorAction SilentlyContinue }

if ($Step -eq "setup") {
    $method = "Phase5Setup.SetupAll"
    $argsList = @("-batchmode", "-quit", "-projectPath", "`"$proj`"", "-executeMethod", $method, "-logFile", "`"$log`"")
} else {
    $method = "Phase5PlayTest.Run"
    $argsList = @("-batchmode", "-projectPath", "`"$proj`"", "-executeMethod", $method, "-logFile", "`"$log`"")
}
Write-Host "UNITY $method log=$log"
$sw = [System.Diagnostics.Stopwatch]::StartNew()
$p = Start-Process -FilePath $unity -ArgumentList $argsList -PassThru -WindowStyle Hidden
# batchmode on this machine sometimes lingers after "Batchmode quit successfully invoked" - never block forever
$done = $p.WaitForExit(360000)
if (-not $done) {
    Start-Sleep -Seconds 25
    if (-not $p.HasExited) { Write-Host "UNITY_LINGER kill pid=$($p.Id)"; Stop-Process -Id $p.Id -Force -ErrorAction SilentlyContinue }
}
$code = if ($done) { $p.ExitCode } else { -1 }
Write-Host "UNITY_EXIT $code elapsed=$([math]::Round($sw.Elapsed.TotalSeconds,1))s"
if (Test-Path $log) {
    Select-String -Path $log -Pattern "PHASE5_|ENV_|HOME_|UPGRADE_|AUDIO_|error CS|Scripts have compiler errors|Aborting batchmode|Exception:|ERROR" |
        ForEach-Object { $_.Line } | Select-Object -Last 180
    if ($code -ne 0) {
        if ($Step -eq "setup" -and (Select-String -Path $log -Pattern "PHASE5_SETUP_OK" -Quiet)) { $code = 0 }
        if ($Step -eq "test" -and (Select-String -Path $log -Pattern "PHASE5_TEST_EXIT code=0" -Quiet)) { $code = 0 }
    }
}
exit $code
