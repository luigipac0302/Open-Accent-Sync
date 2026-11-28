$ErrorActionPreference = 'SilentlyContinue'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
. (Join-Path $here 'Strings.ps1')

$startup = [Environment]::GetFolderPath('Startup')
$desktop = [Environment]::GetFolderPath('Desktop')
$programs = [Environment]::GetFolderPath('Programs')
Get-Process -Name 'OpenRGB-Accent-Sync' | Stop-Process -Force
Get-CimInstance Win32_Process -Filter "Name = 'powershell.exe'" | Where-Object { $_.CommandLine -like '*OpenRGB-Accent-Sync.ps1*' } | ForEach-Object { Stop-Process -Id $_.ProcessId -Force }
Remove-ItemProperty -Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -Name 'OpenRGBAccentSync'
Remove-Item -LiteralPath (Join-Path $startup 'OpenRGB Accent Sync.lnk') -Force
Remove-Item -LiteralPath (Join-Path $desktop 'OpenRGB Accent Sync.lnk') -Force
Remove-Item -LiteralPath (Join-Path $programs 'OpenRGB Accent Sync') -Recurse -Force
$dir = Join-Path $env:LOCALAPPDATA 'OpenRGBAccentSync'
Start-Sleep -Milliseconds 400
Remove-Item -LiteralPath $dir -Recurse -Force
Write-Host (T 'un_done') -ForegroundColor Green
Wait-Key
