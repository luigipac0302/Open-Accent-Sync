param(
    [Parameter(Mandatory = $true)][string]$OutFile,
    [string]$SourceDir = '',
    [switch]$Standalone
)
$ErrorActionPreference = 'Stop'

# $PSScriptRoot pode vir vazio como valor padrão de parâmetro; calcula a pasta aqui.
if ([string]::IsNullOrWhiteSpace($SourceDir)) {
    if ($PSScriptRoot) { $SourceDir = $PSScriptRoot }
    else { $SourceDir = Split-Path -Parent $MyInvocation.MyCommand.Path }
}
. (Join-Path $SourceDir 'Strings.ps1')

function Invoke-Build {
    # Usa o compilador C# que já acompanha o Windows (.NET Framework 4.x). Nada é baixado.
    $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    if (-not (Test-Path -LiteralPath $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
    if (-not (Test-Path -LiteralPath $csc)) { throw (T 'err_nocsc') }

    $src = Join-Path $SourceDir 'OpenRGB-Accent-Sync.cs'
    $ico = Join-Path $SourceDir 'OpenRGB-Accent-Sync.ico'
    foreach ($f in $src, $ico) { if (-not (Test-Path -LiteralPath $f)) { throw (T 'err_nofile' $f) } }

    $cscArgs = @(
        '/nologo', '/target:winexe', '/optimize+', '/utf8output',
        "/out:$OutFile",
        "/win32icon:$ico",
        "/resource:$ico,AppIcon.ico",
        '/r:System.dll', '/r:System.Core.dll', '/r:System.Drawing.dll',
        '/r:System.Windows.Forms.dll', '/r:System.Web.Extensions.dll',
        $src
    )
    if (Test-Path -LiteralPath $OutFile) { Remove-Item -LiteralPath $OutFile -Force }
    $output = & $csc $cscArgs 2>&1 | Out-String
    if ($LASTEXITCODE -ne 0 -or -not (Test-Path -LiteralPath $OutFile)) {
        throw (T 'err_compile' $output)
    }
    Write-Host (T 'log_exeok' $OutFile) -ForegroundColor Green
}

if ($Standalone) {
    Write-Host (T 'msg_compiling')
    $code = 0
    try {
        Invoke-Build
        Write-Host ''
        Write-Host (T 'gen_ok') -ForegroundColor Green
    } catch {
        Write-Host $_.Exception.Message -ForegroundColor Red
        Write-Host ''
        Write-Host (T 'gen_fail') -ForegroundColor Yellow
        $code = 1
    }
    Wait-Key
    exit $code
} else {
    Invoke-Build
}
