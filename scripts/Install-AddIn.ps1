<#
.SYNOPSIS
  Cài đặt Kickstart Inventor Add-in vào ApplicationPlugins (hoặc thư mục Addins cổ điển).

.PARAMETER Configuration
  Debug hoặc Release (mặc định Release).

.PARAMETER Mode
  Bundle (khuyến nghị) | AddinsFolder

.EXAMPLE
  .\Install-AddIn.ps1 -Configuration Release -Mode Bundle
#>
[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release')]
    [string] $Configuration = 'Release',

    [ValidateSet('Bundle', 'AddinsFolder')]
    [string] $Mode = 'Bundle',

    [string] $SolutionDir = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
)

$ErrorActionPreference = 'Stop'

$project = Join-Path $SolutionDir 'src\InventorAddin\InventorAddin.csproj'
$outDir = Join-Path $SolutionDir "src\InventorAddin\bin\x64\$Configuration\net8.0-windows"

Write-Host "Building $project ($Configuration|x64) against real Inventor Interop..." -ForegroundColor Cyan
dotnet build $project -c $Configuration -p:Platform=x64 -p:UseInventorStub=false
if ($LASTEXITCODE -ne 0) { throw "Build failed." }

if (-not (Test-Path $outDir)) {
    # SDK may omit platform folder depending on props
    $alt = Join-Path $SolutionDir "src\InventorAddin\bin\$Configuration\net8.0-windows"
    if (Test-Path $alt) { $outDir = $alt }
}

if (-not (Test-Path (Join-Path $outDir 'InventorAddin.dll'))) {
    throw "Không tìm thấy InventorAddin.dll trong $outDir. Hãy kiểm tra đường dẫn output."
}

# Không đóng gói stub Autodesk.Inventor.Interop.dll
$stubMarker = Join-Path $outDir 'Autodesk.Inventor.Interop.dll'
if (Test-Path $stubMarker) {
    Write-Warning "Phát hiện Autodesk.Inventor.Interop.dll trong output — có thể là stub. Xóa trước khi cài."
    Remove-Item $stubMarker -Force
}

if ($Mode -eq 'Bundle') {
    $bundleRoot = Join-Path $env:ProgramData 'Autodesk\ApplicationPlugins\KickstartInventor.bundle'
    $contents = Join-Path $bundleRoot 'Contents'

    Write-Host "Cài Bundle -> $bundleRoot" -ForegroundColor Cyan
    New-Item -ItemType Directory -Force -Path $contents | Out-Null

    Copy-Item (Join-Path $SolutionDir 'src\InventorAddin\Bundle\PackageContents.xml') $bundleRoot -Force
    Copy-Item (Join-Path $SolutionDir 'src\InventorAddin\Bundle\InventorAddin.addin') $contents -Force

    Get-ChildItem $outDir -File | Where-Object {
        $_.Extension -in '.dll', '.json', '.pdb' -or
        $_.Name -like '*.deps.json' -or
        $_.Name -like '*.runtimeconfig.json' -or
        $_.Name -like '*.comhost.dll'
    } | ForEach-Object {
        Copy-Item $_.FullName $contents -Force
    }

    # Config mẫu
    $cfgSrc = Join-Path $outDir 'Config'
    if (Test-Path $cfgSrc) {
        Copy-Item $cfgSrc (Join-Path $contents 'Config') -Recurse -Force
    }

    # .addin Assembly path is relative to the .addin location (Contents\)
    Write-Host "Đã cài ApplicationPlugin bundle." -ForegroundColor Green
}
else {
    $addins = Join-Path $env:ProgramData 'Autodesk\Inventor 2026\Addins'
    New-Item -ItemType Directory -Force -Path $addins | Out-Null
    $target = Join-Path $addins 'KickstartInventor'
    New-Item -ItemType Directory -Force -Path $target | Out-Null

    Get-ChildItem $outDir -File | Copy-Item -Destination $target -Force
    if (Test-Path (Join-Path $outDir 'Config')) {
        Copy-Item (Join-Path $outDir 'Config') (Join-Path $target 'Config') -Recurse -Force
    }

    $addinSrc = Join-Path $SolutionDir 'src\InventorAddin\Bundle\InventorAddin.addin'
    $addinDst = Join-Path $addins 'KickstartInventor.addin'
    # Point Assembly to full path of DLL for classic Addins folder
    [xml]$xml = Get-Content $addinSrc
    $xml.Addin.Assembly = (Join-Path $target 'InventorAddin.dll')
    $xml.Save($addinDst)
    Write-Host "Đã cài .addin vào $addins" -ForegroundColor Green
}

Write-Host "Khởi động lại Autodesk Inventor 2026, rồi kiểm tra tab ribbon 'Kickstart'." -ForegroundColor Yellow
