# Phase 6 - rebuild the Windows PC build with the supplier delivery system included.
# Delegates to the proven PC build pipeline (Builds/PC/PhoneShopSimulator_Win64).
$ErrorActionPreference = "Stop"
& powershell -NoProfile -ExecutionPolicy Bypass -File "$PSScriptRoot\build_pc.ps1"
exit $LASTEXITCODE
