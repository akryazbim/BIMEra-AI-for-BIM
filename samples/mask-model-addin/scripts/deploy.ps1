# Copies the built add-in into Revit's per-user Addins folder (no admin rights needed).
#   powershell -ExecutionPolicy Bypass -File scripts\deploy.ps1 -RevitVersion 2027
# Revit must be closed: it locks the DLL while it runs, and it only reads add-ins when it starts.
param(
  [ValidateSet('2023','2024','2025','2026','2027')][string]$RevitVersion = '2027',
  [string]$Name = 'BIMEra.MaskModel',
  [string]$Configuration = 'Release'
)
$ErrorActionPreference = 'Stop'
if (Get-Process -Name Revit -ErrorAction SilentlyContinue) {
  throw "Revit is running. Close Revit (save your work first), then run this again."
}
$root  = Split-Path $PSScriptRoot -Parent
$build = Join-Path $root "src\$Name\bin\$Configuration\$RevitVersion"
if (-not (Test-Path (Join-Path $build "$Name.dll"))) {
  throw "No build in $build. Build first: dotnet build src\$Name\$Name.csproj -c $Configuration -p:RevitVersion=$RevitVersion"
}
$addins = Join-Path $env:APPDATA "Autodesk\Revit\Addins\$RevitVersion"
$target = Join-Path $addins $Name
New-Item -ItemType Directory -Path $target -Force | Out-Null
# Only our own files: the DLL (+ .pdb and .json files .NET needs) into our sub-folder, the .addin next to it.
Get-ChildItem $build -File | Where-Object { $_.Extension -in '.dll', '.pdb', '.json' } | Copy-Item -Destination $target -Force
Copy-Item (Join-Path $build "$Name.addin") -Destination $addins -Force
Write-Host "Deployed $Name for Revit $RevitVersion to $addins"
Write-Host "Start Revit $RevitVersion. If Revit asks about an unsigned add-in, choose 'Always Load'."
