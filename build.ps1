<#
.SYNOPSIS
    Build script for Discord Quest Completer
.DESCRIPTION
    Compiles the C# source into a single .exe with embedded icon using classic csc.exe (.NET Framework 4.0).
    Requires: Windows with .NET Framework 4.x installed (standard on Windows 10/11).
    No .NET SDK required.
.PARAMETER Clean
    Remove build output directory before building.
.PARAMETER Release
    Build with /optimize+ flag.
.PARAMETER Version
    Assembly version to embed (e.g. "1.0.0"). Default: 1.0.0
#>

param(
    [switch]$Clean,
    [switch]$Release,
    [string]$Version = "1.0.0"
)

$ErrorActionPreference = "Stop"

$root = $PSScriptRoot
$src = Join-Path $root "PersistentLauncher.cs"
$iconWebp = Join-Path $root "icone.webp"
$outDir = Join-Path $root "out"
$exeOut = Join-Path $outDir "DiscordQuestCompleter.exe"
$makeIcoSrc = Join-Path $root "makeico.cs"
$makeIcoExe = Join-Path $outDir "makeico.exe"
$appIco = Join-Path $outDir "app.ico"

# Auto-detect csc.exe (prefer Framework64, fallback to Framework)
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) {
    $csc = "C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe"
}
if (-not (Test-Path $csc)) {
    Write-Error "csc.exe não encontrado. Verifique se .NET Framework 4.x está instalado."
    exit 1
}

$wpfCore = "C:\Windows\Microsoft.NET\assembly\GAC_64\PresentationCore\v4.0_4.0.0.0__31bf3856ad364e35\PresentationCore.dll"
$wpfBase = "C:\Windows\Microsoft.NET\assembly\GAC_MSIL\WindowsBase\v4.0_4.0.0.0__31bf3856ad364e35\WindowsBase.dll"
$xaml = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\System.Xaml.dll"

if ($Clean) {
    Write-Host "Limpando build anterior..." -ForegroundColor Yellow
    if (Test-Path $outDir) { Remove-Item $outDir -Recurse -Force }
}

if (-not (Test-Path $csc)) {
    Write-Error "csc.exe não encontrado em $csc"
    exit 1
}
if (-not (Test-Path $src)) {
    Write-Error "PersistentLauncher.cs não encontrado em $src"
    exit 1
}
if (-not (Test-Path $iconWebp)) {
    Write-Error "icone.webp não encontrado em $iconWebp. Coloque o ícone na raiz do projeto."
    exit 1
}

New-Item -ItemType Directory -Path $outDir -Force | Out-Null

# 1. Compile makeico.cs (WebP -> ICO converter using WPF/WIC)
Write-Host "Compilando conversor WebP->ICO..." -ForegroundColor Cyan
& $csc /nologo /target:exe /out:$makeIcoExe `
    /r:System.dll /r:System.Core.dll /r:System.Xaml.dll `
    /r:"$wpfCore" /r:"$wpfBase" `
    $makeIcoSrc
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

# 2. Convert icone.webp -> app.ico (16,32,48,256)
Write-Host "Convertendo icone.webp para app.ico..." -ForegroundColor Cyan
& $makeIcoExe $iconWebp $appIco
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
if (-not (Test-Path $appIco)) { Write-Error "app.ico não foi gerado"; exit 1 }

# 3. Compile main executable with embedded icon
Write-Host "Compilando DiscordQuestCompleter.exe com ícone embutido..." -ForegroundColor Cyan
$target = "/target:winexe"
$optimize = if ($Release) { "/optimize+" } else { "" }
& $csc /nologo $target $optimize `
    "/win32icon:$appIco" `
    /out:$exeOut `
    /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll /r:System.Core.dll `
    $src
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Write-Host "`nBuild concluído com sucesso!" -ForegroundColor Green
Write-Host "Executável: $exeOut" -ForegroundColor Green
$size = (Get-Item $exeOut).Length
Write-Host "Tamanho: $([math]::Round($size/1KB,1)) KB" -ForegroundColor Green
Write-Host "Versão: $Version" -ForegroundColor Green