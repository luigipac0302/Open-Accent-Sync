$ErrorActionPreference = 'Stop'
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
Add-Type -AssemblyName System.Windows.Forms
[System.Windows.Forms.Application]::EnableVisualStyles()

$appVersion = '1.0'
$appTitle = "OpenRGB Accent Sync $appVersion"
$source = Split-Path -Parent $MyInvocation.MyCommand.Path
. (Join-Path $source 'Strings.ps1')

$installDir = Join-Path $env:LOCALAPPDATA 'OpenRGBAccentSync'
$openRgbDir = Join-Path $env:LOCALAPPDATA 'Programs\OpenRGB\Portable'
$configPath = Join-Path $installDir 'config.json'
$logPath = Join-Path $installDir 'install.log'
New-Item -ItemType Directory -Path $installDir -Force | Out-Null

function Install-Log([string]$Message) {
    try { Add-Content -LiteralPath $logPath -Value ('{0}  {1}' -f (Get-Date -Format 'yyyy-MM-dd HH:mm:ss'), $Message) -Encoding UTF8 } catch {}
}
function Find-OpenRGB {
    $candidates = @()
    if (Test-Path -LiteralPath $configPath) {
        try { $oldCfg = Get-Content -LiteralPath $configPath -Raw | ConvertFrom-Json; if ($oldCfg.OpenRGBPath) { $candidates += [string]$oldCfg.OpenRGBPath } } catch {}
    }
    $candidates += @(
        (Join-Path $env:ProgramFiles 'OpenRGB\OpenRGB.exe'),
        (Join-Path $env:LOCALAPPDATA 'Programs\OpenRGB\OpenRGB.exe'),
        (Join-Path $env:LOCALAPPDATA 'OpenRGB\OpenRGB.exe'),
        (Join-Path $openRgbDir 'OpenRGB.exe')
    )
    foreach ($candidate in $candidates) {
        if ($candidate -and (Test-Path -LiteralPath $candidate -PathType Leaf)) { return (Resolve-Path -LiteralPath $candidate).Path }
    }
    return $null
}
function Show-InstallChoice {
    $form = New-Object Windows.Forms.Form
    $form.Text = 'OpenRGB Accent Sync - OpenRGB'
    $form.Size = New-Object Drawing.Size(510, 265)
    $form.StartPosition = 'CenterScreen'
    $form.FormBorderStyle = 'FixedDialog'
    $form.MaximizeBox = $false; $form.MinimizeBox = $false
    $form.BackColor = [Drawing.Color]::FromArgb(22,24,30)
    $form.ForeColor = [Drawing.Color]::FromArgb(239,241,246)
    $form.Font = New-Object Drawing.Font('Segoe UI', 9)
    $heading = New-Object Windows.Forms.Label
    $heading.Text = (T 'choice_q')
    $heading.Font = New-Object Drawing.Font('Segoe UI Semibold', 14)
    $heading.AutoSize = $true; $heading.Location = '22,18'; $form.Controls.Add($heading)
    $sub = New-Object Windows.Forms.Label
    $sub.Text = (T 'choice_need')
    $sub.AutoSize = $true; $sub.Location = '24,55'; $sub.ForeColor = [Drawing.Color]::FromArgb(165,172,187); $form.Controls.Add($sub)
    $download = New-Object Windows.Forms.Button
    $download.Text = (T 'choice_download')
    $download.Location = '24,100'; $download.Size = '440,42'
    $download.FlatStyle = 'Flat'; $download.FlatAppearance.BorderSize = 0
    $download.BackColor = [Drawing.Color]::FromArgb(0,120,212); $download.ForeColor = [Drawing.Color]::White
    $download.Font = New-Object Drawing.Font('Segoe UI Semibold', 10)
    $download.DialogResult = [Windows.Forms.DialogResult]::Yes; $form.Controls.Add($download)
    $existing = New-Object Windows.Forms.Button
    $existing.Text = (T 'choice_have')
    $existing.Location = '24,151'; $existing.Size = '440,36'
    $existing.FlatStyle = 'Flat'; $existing.BackColor = [Drawing.Color]::FromArgb(43,48,59)
    $existing.ForeColor = $form.ForeColor; $existing.DialogResult = [Windows.Forms.DialogResult]::No
    $form.Controls.Add($existing)
    $cancel = New-Object Windows.Forms.Button
    $cancel.Text = (T 'cancel'); $cancel.Location = '364,198'; $cancel.Size = '100,30'
    $cancel.FlatStyle = 'Flat'; $cancel.BackColor = [Drawing.Color]::FromArgb(43,48,59)
    $cancel.ForeColor = $form.ForeColor; $cancel.DialogResult = [Windows.Forms.DialogResult]::Cancel
    $form.Controls.Add($cancel)
    $form.AcceptButton = $download; $form.CancelButton = $cancel
    $result = $form.ShowDialog(); $form.Dispose()
    return $result
}
function Get-OfficialPortableAsset {
    $headers = @{ 'User-Agent' = "OpenRGB-Accent-Sync-Installer/$appVersion"; 'Accept' = 'application/json' }
    $api = 'https://codeberg.org/api/v1/repos/OpenRGB/OpenRGB/releases/latest'
    try {
        Install-Log (T 'log_api' $api)
        $release = Invoke-RestMethod -Uri $api -Headers $headers -Method Get -TimeoutSec 45
        $asset = $release.assets | Where-Object { $_.name -match '^OpenRGB_[0-9.]+_Windows_64_[0-9a-fA-F]+\.zip$' } | Select-Object -First 1
        if ($asset -and $asset.browser_download_url) {
            return [pscustomobject]@{ Name = $asset.name; Url = [string]$asset.browser_download_url; Version = [string]$release.tag_name; Digest = [string]$asset.digest }
        }
        throw (T 'err_noasset')
    } catch {
        Install-Log (T 'log_apidown' $_.Exception.Message)
        # Alternativa: lê a página oficial de downloads do OpenRGB (nunca um espelho de terceiros).
        $page = Invoke-WebRequest -Uri 'https://openrgb.org/releases.html' -Headers @{ 'User-Agent' = "OpenRGB-Accent-Sync-Installer/$appVersion" } -UseBasicParsing -TimeoutSec 45
        $match = [regex]::Match($page.Content, 'https://codeberg\.org/OpenRGB/OpenRGB/releases/download/release_[^"''\s]+/OpenRGB_[0-9.]+_Windows_64_[0-9a-fA-F]+\.zip')
        if (-not $match.Success) { throw (T 'err_nopage') }
        $url = $match.Value
        $name = [IO.Path]::GetFileName(([Uri]$url).AbsolutePath)
        return [pscustomobject]@{ Name = $name; Url = $url; Version = (T 'ver_site'); Digest = '' }
    }
}
function Download-OpenRGB {
    $running = Get-Process -Name OpenRGB -ErrorAction SilentlyContinue
    if ($running) {
        $answer = [Windows.Forms.MessageBox]::Show((T 'ask_close'), 'OpenRGB Accent Sync', [Windows.Forms.MessageBoxButtons]::YesNo, [Windows.Forms.MessageBoxIcon]::Question)
        if ($answer -ne [Windows.Forms.DialogResult]::Yes) { throw (T 'err_dlcancel') }
        $running | Stop-Process -Force
        Start-Sleep -Seconds 2
    }
    $asset = Get-OfficialPortableAsset
    $uri = [Uri]$asset.Url
    if ($uri.Scheme -ne 'https' -or $uri.Host -ne 'codeberg.org' -or $uri.AbsolutePath -notmatch '^/OpenRGB/OpenRGB/releases/download/') {
        throw (T 'err_url')
    }
    $tempZip = Join-Path $env:TEMP 'OpenRGB-Accent-Sync-OpenRGB.zip'
    $stage = Join-Path $env:TEMP ('OpenRGB-Accent-Sync-Stage-' + [guid]::NewGuid().ToString('N'))
    try {
        Write-Host (T 'msg_downloading' $asset.Version, $asset.Name) -ForegroundColor Cyan
        Install-Log (T 'log_dlstart' $asset.Url)
        Invoke-WebRequest -Uri $asset.Url -OutFile $tempZip -Headers @{ 'User-Agent' = "OpenRGB-Accent-Sync-Installer/$appVersion" } -UseBasicParsing -TimeoutSec 300
        if (-not (Test-Path -LiteralPath $tempZip) -or (Get-Item -LiteralPath $tempZip).Length -lt 1MB) { throw (T 'err_dlbad') }
        if ($asset.Digest -match '^sha256:([0-9a-fA-F]{64})$') {
            $actual = (Get-FileHash -LiteralPath $tempZip -Algorithm SHA256).Hash
            if ($actual -ne $Matches[1].ToUpperInvariant()) { throw (T 'err_sha') }
            Install-Log (T 'log_shaok')
        } else { Install-Log (T 'log_nosha') }
        New-Item -ItemType Directory -Path $stage -Force | Out-Null
        Expand-Archive -LiteralPath $tempZip -DestinationPath $stage -Force
        $exe = Get-ChildItem -LiteralPath $stage -Filter 'OpenRGB.exe' -File -Recurse | Select-Object -First 1
        if (-not $exe) { throw (T 'err_noexe') }
        $stagedRoot = $exe.Directory.FullName
        if (Test-Path -LiteralPath $openRgbDir) { Remove-Item -LiteralPath $openRgbDir -Recurse -Force }
        New-Item -ItemType Directory -Path $openRgbDir -Force | Out-Null
        Copy-Item -Path (Join-Path $stagedRoot '*') -Destination $openRgbDir -Recurse -Force
        $finalExe = Join-Path $openRgbDir 'OpenRGB.exe'
        if (-not (Test-Path -LiteralPath $finalExe -PathType Leaf)) {
            $copied = Get-ChildItem -LiteralPath $openRgbDir -Filter 'OpenRGB.exe' -File -Recurse | Select-Object -First 1
            if (-not $copied) { throw (T 'err_nofinal') }
            $finalExe = $copied.FullName
        }
        Install-Log (T 'log_orgbinst' $finalExe)
        return $finalExe
    } finally {
        Remove-Item -LiteralPath $tempZip -Force -ErrorAction SilentlyContinue
        Remove-Item -LiteralPath $stage -Recurse -Force -ErrorAction SilentlyContinue
    }
}

try {
    # Encerra instâncias antigas (script PowerShell da versão anterior e o próprio .exe) antes de substituir os arquivos.
    Get-CimInstance Win32_Process -Filter "Name = 'powershell.exe'" -ErrorAction SilentlyContinue |
        Where-Object { $_.CommandLine -like '*OpenRGB-Accent-Sync.ps1*' } |
        ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue }
    Get-Process -Name 'OpenRGB-Accent-Sync' -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
    Start-Sleep -Milliseconds 500

    $openRgb = Find-OpenRGB
    if ($openRgb) {
        $choice = [Windows.Forms.MessageBox]::Show((T 'ask_keep' $openRgb), $appTitle, [Windows.Forms.MessageBoxButtons]::YesNoCancel, [Windows.Forms.MessageBoxIcon]::Question)
        if ($choice -eq [Windows.Forms.DialogResult]::Cancel) { Write-Host (T 'cancelled'); Wait-Key; exit 0 }
        if ($choice -eq [Windows.Forms.DialogResult]::No) { $openRgb = Download-OpenRGB }
    } else {
        $choice = Show-InstallChoice
        if ($choice -eq [Windows.Forms.DialogResult]::Cancel) { Write-Host (T 'cancelled'); Wait-Key; exit 0 }
        if ($choice -eq [Windows.Forms.DialogResult]::Yes) {
            $openRgb = Download-OpenRGB
        } elseif ($choice -eq [Windows.Forms.DialogResult]::No) {
            $dialog = New-Object Windows.Forms.OpenFileDialog
            $dialog.Title = (T 'dlg_select')
            $dialog.Filter = 'OpenRGB.exe|OpenRGB.exe'
            $dialog.CheckFileExists = $true
            if ($dialog.ShowDialog() -ne [Windows.Forms.DialogResult]::OK) { throw (T 'err_noselect') }
            $openRgb = $dialog.FileName
            $dialog.Dispose()
        }
    }
    if (-not $openRgb -or -not (Test-Path -LiteralPath $openRgb -PathType Leaf)) { throw (T 'err_nopath') }

    # Mantém as preferências já salvas e o estado da inicialização com o Windows.
    $oldConfig = $null
    if (Test-Path -LiteralPath $configPath) { try { $oldConfig = Get-Content -LiteralPath $configPath -Raw | ConvertFrom-Json } catch {} }
    $trayStart = $true; $syncEnabled = $true; $effect = 'Static'; $speed = 50; $transitionMs = 1500; $language = 'auto'
    if ($null -ne $oldConfig) {
        if ($null -ne $oldConfig.TrayStart) { $trayStart = [bool]$oldConfig.TrayStart }
        if ($null -ne $oldConfig.SyncEnabled) { $syncEnabled = [bool]$oldConfig.SyncEnabled }
        if (@('Static', 'Wave', 'Breathing') -contains [string]$oldConfig.Effect) { $effect = [string]$oldConfig.Effect }
        if ($null -ne $oldConfig.Speed) { $speed = [int]$oldConfig.Speed }
        if ($null -ne $oldConfig.TransitionMs) { $transitionMs = [int]$oldConfig.TransitionMs }
        if ($oldConfig.Language) { $language = [string]$oldConfig.Language }
    }
    $startupFolder = [Environment]::GetFolderPath('Startup')
    $startupLink = Join-Path $startupFolder 'OpenRGB Accent Sync.lnk'
    $runKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
    $startupWasEnabled = (Test-Path -LiteralPath $startupLink) -or [bool](Get-ItemProperty -Path $runKey -Name 'OpenRGBAccentSync' -ErrorAction SilentlyContinue)

    # Compila o programa (C#) com o compilador que já vem no Windows - não baixa nada.
    $exePath = Join-Path $installDir 'OpenRGB-Accent-Sync.exe'
    Write-Host (T 'msg_compiling')
    Install-Log (T 'log_compiling')
    & (Join-Path $source 'Compilar.ps1') -OutFile $exePath -SourceDir $source
    Install-Log (T 'log_exeok' $exePath)
    # Limpa arquivos de versões antigas (script PowerShell + launcher VBS).
    foreach ($old in 'OpenRGB-Accent-Sync.ps1', 'OpenRGB-Accent-Sync.vbs', 'OpenRGB-Accent-Sync.ico') {
        Remove-Item -LiteralPath (Join-Path $installDir $old) -Force -ErrorAction SilentlyContinue
    }
    [pscustomobject]@{ OpenRGBPath = $openRgb; SyncEnabled = $syncEnabled; TrayStart = $trayStart; Effect = $effect; Speed = $speed; TransitionMs = $transitionMs; Language = $language } | ConvertTo-Json | Set-Content -LiteralPath $configPath -Encoding UTF8

    $ws = New-Object -ComObject WScript.Shell
    function New-AppShortcut([string]$Path) {
        $shortcut = $ws.CreateShortcut($Path)
        $shortcut.TargetPath = $exePath
        $shortcut.WorkingDirectory = $installDir
        $shortcut.IconLocation = $exePath + ',0'
        $shortcut.Description = 'OpenRGB Accent Sync'
        $shortcut.Save()
    }
    $desktop = [Environment]::GetFolderPath('Desktop')
    New-AppShortcut (Join-Path $desktop 'OpenRGB Accent Sync.lnk')
    $startMenu = Join-Path ([Environment]::GetFolderPath('Programs')) 'OpenRGB Accent Sync'
    New-Item -ItemType Directory -Path $startMenu -Force | Out-Null
    New-AppShortcut (Join-Path $startMenu 'OpenRGB Accent Sync.lnk')

    # A inicialização com o Windows usa a chave Run (sem atalho na pasta Startup).
    Remove-Item -LiteralPath $startupLink -Force -ErrorAction SilentlyContinue
    if ((-not $oldConfig) -or $startupWasEnabled) {
        $cmd = '"' + $exePath + '"'
        if ($trayStart) { $cmd += ' --tray' }
        Set-ItemProperty -Path $runKey -Name 'OpenRGBAccentSync' -Value $cmd
    } else {
        Remove-ItemProperty -Path $runKey -Name 'OpenRGBAccentSync' -ErrorAction SilentlyContinue
    }

    Install-Log (T 'log_done' $openRgb)
    Write-Host ''
    Write-Host (T 'msg_ok' $appVersion) -ForegroundColor Green
    Write-Host ('OpenRGB: ' + $openRgb) -ForegroundColor Cyan
    Write-Host (T 'msg_exe' $exePath) -ForegroundColor Cyan
    Write-Host (T 'msg_shortcuts')
    Start-Process -FilePath $exePath
    Wait-Key
} catch {
    Install-Log (T 'err_prefix' $_.Exception.Message)
    [Windows.Forms.MessageBox]::Show((T 'err_install' $_.Exception.Message, $installDir), $appTitle, [Windows.Forms.MessageBoxButtons]::OK, [Windows.Forms.MessageBoxIcon]::Error) | Out-Null
    Write-Host (T 'err_prefix' $_.Exception.Message) -ForegroundColor Red
    Wait-Key
    exit 1
}
