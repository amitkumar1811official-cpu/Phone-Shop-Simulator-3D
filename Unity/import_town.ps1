# Phase 1: copy the exported town + data into the Unity project, then run the
# editor import script in batch mode. Usage:
#   powershell -ExecutionPolicy Bypass -File Unity\import_town.ps1 [-PreviewsOnly]
param([switch]$PreviewsOnly)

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
$exports = Join-Path $root "Blender\exports"
$town = Join-Path $proj "Assets\Town"
$logs = Join-Path $root "Blender\exports"
$log = Join-Path $logs "unity_import.log"

New-Item -ItemType Directory -Force -Path (Join-Path $town "Models"), (Join-Path $town "Data"), "$town\Materials", "$town\Textures" | Out-Null

if (-not $PreviewsOnly) {
    Copy-Item (Join-Path $exports "IndianTown.fbx") (Join-Path $town "Models\IndianTown.fbx") -Force
    Copy-Item (Join-Path $exports "IndianTown_meta.json") (Join-Path $town "Data\IndianTown_meta.json") -Force
    Copy-Item (Join-Path $exports "IndianTown_markers.json") (Join-Path $town "Data\IndianTown_markers.json") -Force
    Copy-Item (Join-Path $exports "IndianTown_materials.json") (Join-Path $town "Data\IndianTown_materials.json") -Force
    Write-Host "COPIED town assets into $town"
    $method = "TownImportSetup.ImportAndSetup"
} else {
    $method = "TownImportSetup.RenderPreviews"
}

$argsList = @(
    "-batchmode", "-quit",
    "-projectPath", "`"$proj`"",
    "-executeMethod", $method,
    "-logFile", "`"$log`""
)
Write-Host "UNITY $method"
$p = Start-Process -FilePath $unity -ArgumentList $argsList -PassThru -Wait -WindowStyle Hidden
Write-Host "UNITY_EXIT $($p.ExitCode)"
if (Test-Path $log) {
    Select-String -Path $log -Pattern "TOWN_|error CS|Exception|Scripts have compiler errors|Aborting batchmode" |
        ForEach-Object { $_.Line } | Select-Object -Last 70
}
exit $p.ExitCode
