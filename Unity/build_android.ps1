# Android (ARM64 APK) build runner.
#   powershell -ExecutionPolicy Bypass -File Unity\build_android.ps1
# Output: Builds\Android\PhoneShopSimulator.apk
# Log:    Blender\exports\unity_android_build.log
# First run: switches the active build target to Android (long import), compiles IL2CPP (NDK r27c) + Gradle.
# NOTE: Android tools (OpenJDK 17, SDK, NDK r27c) must live in AndroidPlayer\OpenJDK, AndroidPlayer\SDK, AndroidPlayer\NDK.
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
$log = Join-Path $root "Blender\exports\unity_android_build.log"
if (Test-Path $log) { Remove-Item $log -Force -ErrorAction SilentlyContinue }

$argsList = @("-batchmode", "-quit", "-projectPath", "`"$proj`"", "-executeMethod", "AndroidBuild.BuildApk", "-logFile", "`"$log`"")
Write-Host "UNITY AndroidBuild.BuildApk log=$log"
$sw = [System.Diagnostics.Stopwatch]::StartNew()
$p = Start-Process -FilePath $unity -ArgumentList $argsList -PassThru -WindowStyle Hidden
$done = $p.WaitForExit(3600000)
if (-not $done) {
    Start-Sleep -Seconds 20
    if (-not $p.HasExited) { Write-Host "UNITY_LINGER kill pid=$($p.Id)"; Stop-Process -Id $p.Id -Force -ErrorAction SilentlyContinue }
}
$code = if ($done) { $p.ExitCode } else { -1 }
Write-Host "UNITY_EXIT $code elapsed=$([math]::Round($sw.Elapsed.TotalSeconds,1))s"
if (Test-Path $log) {
    Select-String -Path $log -Pattern "ANDROID_BUILD_|error CS|Scripts have compiler errors|Aborting batchmode|Exception:|Build completed|error:|FAILURE: Build failed|NDK|SDK" |
        ForEach-Object { $_.Line } | Select-Object -Last 60
    if ($code -ne 0 -and (Select-String -Path $log -Pattern "ANDROID_BUILD_OK" -Quiet)) { $code = 0 }
}
exit $code
