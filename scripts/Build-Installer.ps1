<#
.SYNOPSIS
  Build Release, stage the ApplicationPlugins bundle, and compile InventorAddin-Setup.exe with Inno Setup.

.DESCRIPTION
  Phải chạy trên Windows x64 đã cài:
    - Autodesk Inventor 2026 (file Autodesk.Inventor.Interop.dll)
    - .NET 8 SDK
    - Inno Setup 6 (ISCC.exe) — winget install JRSoftware.InnoSetup

  Kết quả: dist\InventorAddin-Setup.exe (tại root repo).

.PARAMETER SelfContained
  Publish kèm .NET 8 runtime (file cài lớn hơn; installer bỏ bước kiểm tra Desktop Runtime).

.EXAMPLE
  .\Build-Installer.ps1
  .\Build-Installer.ps1 -SelfContained
#>
[CmdletBinding()]
param(
    [switch] $SelfContained,

    [string] $SolutionDir = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path,

    [string] $InventorInteropDll = 'C:\Program Files\Autodesk\Inventor 2026\Bin\Public Assemblies\Autodesk.Inventor.Interop.dll',

    [string] $Configuration = 'Release'
)

$ErrorActionPreference = 'Stop'

function Write-Need($title, $body) {
    Write-Host ''
    Write-Host "=== THIẾU: $title ===" -ForegroundColor Red
    Write-Host $body
    Write-Host ''
}

function Find-ISCC {
    $cmd = Get-Command 'ISCC.exe' -ErrorAction SilentlyContinue
    if ($cmd) { return $cmd.Source }
    $cmd = Get-Command 'iscc' -ErrorAction SilentlyContinue
    if ($cmd) { return $cmd.Source }

    $candidates = @(
        (Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6\ISCC.exe'),
        (Join-Path $env:ProgramFiles 'Inno Setup 6\ISCC.exe'),
        (Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup 6\ISCC.exe')
    )
    foreach ($p in $candidates) {
        if ($p -and (Test-Path -LiteralPath $p)) { return $p }
    }
    return $null
}

$iss = Join-Path $SolutionDir 'installer\KickstartInventor.iss'
if (-not (Test-Path -LiteralPath $iss)) {
    throw "Không tìm thấy $iss"
}

# --- Preconditions (print how-to, then fail) ---
$missing = $false

if ($env:OS -ne 'Windows_NT') {
    Write-Need 'Windows' @'
Script này tạo Setup.exe bằng Inno Setup — chỉ chạy được trên Windows x64.
Trên Linux chỉ kiểm tra cú pháp file .iss (không ra được installer).
Chạy trên máy Windows (từ root repo):
  cd scripts
  .\Build-Installer.ps1
'@
    $missing = $true
}

if (-not (Test-Path -LiteralPath $InventorInteropDll)) {
    Write-Need 'Autodesk.Inventor.Interop.dll' @"
Không tìm thấy Interop của Inventor 2026:
  $InventorInteropDll

Cần cài Autodesk Inventor 2026 (máy build add-in).
Nếu Interop nằm chỗ khác:
  .\Build-Installer.ps1 -InventorInteropDll 'D:\path\Autodesk.Inventor.Interop.dll'

Không dùng stub Interop cho file cài đặt gửi khách hàng.
"@
    $missing = $true
}

$iscc = Find-ISCC
if (-not $iscc) {
    Write-Need 'Inno Setup (ISCC.exe)' @'
Không tìm thấy Inno Setup Compiler.

Cài (khuyến nghị):
  winget install JRSoftware.InnoSetup

Hoặc tải: https://jrsoftware.org/isinfo.php
Sau khi cài, chạy lại:
  .\Build-Installer.ps1

ISCC.exe thường ở:
  C:\Program Files (x86)\Inno Setup 6\ISCC.exe
'@
    $missing = $true
}

$dotnet = Get-Command dotnet -ErrorAction SilentlyContinue
if (-not $dotnet) {
    Write-Need '.NET 8 SDK' @'
Không tìm thấy lệnh dotnet.
Cài SDK: https://dotnet.microsoft.com/download/dotnet/8.0
'@
    $missing = $true
}

if ($missing) {
    throw 'Thiếu công cụ/file bắt buộc — xem hướng dẫn phía trên. Dừng, chưa tạo Setup.exe.'
}

$project = Join-Path $SolutionDir 'src\InventorAddin\InventorAddin.csproj'
$publishDir = Join-Path $SolutionDir 'dist\publish'
$stageRoot = Join-Path $SolutionDir 'dist\stage'
$bundle = Join-Path $stageRoot 'KickstartInventor.bundle'
$contents = Join-Path $bundle 'Contents'
$dist = Join-Path $SolutionDir 'dist'

Write-Host "Publish $project ($Configuration | win-x64 | UseInventorStub=false | SelfContained=$SelfContained)..." -ForegroundColor Cyan

if (Test-Path $publishDir) { Remove-Item $publishDir -Recurse -Force }
New-Item -ItemType Directory -Force -Path $publishDir | Out-Null

$publishArgs = @(
    'publish', $project,
    '-c', $Configuration,
    '-r', 'win-x64',
    '-p:Platform=x64',
    '-p:UseInventorStub=false',
    "-p:InventorInteropDll=$InventorInteropDll",
    '-p:EnableComHosting=true',
    '-p:EnableWindowsTargeting=true',
    '-p:CopyLocalLockFileAssemblies=true',
    '-o', $publishDir
)
if ($SelfContained) {
    $publishArgs += @('--self-contained', 'true')
}
else {
    $publishArgs += @('--self-contained', 'false')
}

& dotnet @publishArgs
if ($LASTEXITCODE -ne 0) { throw "dotnet publish thất bại (exit $LASTEXITCODE)." }

$dll = Join-Path $publishDir 'InventorAddin.dll'
if (-not (Test-Path $dll)) {
    throw "Publish xong nhưng không có InventorAddin.dll trong $publishDir"
}

$interopOut = Join-Path $publishDir 'Autodesk.Inventor.Interop.dll'
if (Test-Path $interopOut) {
    Write-Warning "Loại Autodesk.Inventor.Interop.dll khỏi gói (Inventor đã cung cấp / tránh lẫn stub)."
    Remove-Item $interopOut -Force
}

Write-Host "Stage bundle -> $bundle" -ForegroundColor Cyan
if (Test-Path $stageRoot) { Remove-Item $stageRoot -Recurse -Force }
New-Item -ItemType Directory -Force -Path $contents | Out-Null

Copy-Item (Join-Path $SolutionDir 'src\InventorAddin\Bundle\PackageContents.xml') $bundle -Force
Copy-Item (Join-Path $SolutionDir 'src\InventorAddin\Bundle\InventorAddin.addin') $contents -Force

Get-ChildItem $publishDir -Force | ForEach-Object {
    if ($_.Name -eq 'Bundle') { return }
    if ($_.Name -eq 'Autodesk.Inventor.Interop.dll') { return }
    if ($_.Extension -in '.pdb', '.xml') { return }
    Copy-Item $_.FullName $contents -Recurse -Force
}

$cfgSrc = Join-Path $publishDir 'Config'
if (Test-Path $cfgSrc) {
    Copy-Item $cfgSrc (Join-Path $contents 'Config') -Recurse -Force
}

if (-not (Test-Path (Join-Path $contents 'InventorAddin.dll'))) {
    throw "Stage thiếu InventorAddin.dll"
}
if (-not (Test-Path (Join-Path $bundle 'PackageContents.xml'))) {
    throw "Stage thiếu PackageContents.xml"
}

New-Item -ItemType Directory -Force -Path $dist | Out-Null

$skipNet = if ($SelfContained) { '1' } else { '0' }

Write-Host "ISCC: $iscc" -ForegroundColor Cyan
& $iscc `
    "/DStagingDir=$bundle" `
    "/DOutputDir=$dist" `
    "/DSkipDotNetCheck=$skipNet" `
    $iss

if ($LASTEXITCODE -ne 0) { throw "ISCC thất bại (exit $LASTEXITCODE)." }

$setup = Join-Path $dist 'InventorAddin-Setup.exe'
if (-not (Test-Path $setup)) {
    throw "ISCC không tạo $setup"
}

Write-Host ''
Write-Host "Đã tạo installer:" -ForegroundColor Green
Write-Host "  $setup"
Write-Host 'Gửi file này cho người dùng cuối. Cài vào %ProgramData%\Autodesk\ApplicationPlugins'
Write-Host 'Đăng GitHub Releases: xem README mục "Tạo file cài đặt và chia sẻ".'
