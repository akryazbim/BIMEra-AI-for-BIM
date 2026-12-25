# Removes exactly what deploy.ps1 copied (our .addin file and our sub-folder). Touches nothing else.
#   powershell -ExecutionPolicy Bypass -File scripts\remove.ps1 -RevitVersion 2027
param(
  [ValidateSet('2023','2024','2025','2026','2027')][string]$RevitVersion = '2027',
  [string]$Name = 'BIMEra.MaskModel'
)
$ErrorActionPreference = 'Stop'
if (Get-Process -Name Revit -ErrorAction SilentlyContinue) { throw "Revit is running. Close Revit first." }
$addins = Join-Path $env:APPDATA "Autodesk\Revit\Addins\$RevitVersion"
$file = Join-Path $addins "$Name.addin"
$dir  = Join-Path $addins $Name
if (Test-Path $file) { Remove-Item $file -Force; Write-Host "Removed $file" }
if (Test-Path $dir)  { Remove-Item $dir -Recurse -Force; Write-Host "Removed $dir" }
Write-Host "Done. Other add-ins in $addins were not touched."
