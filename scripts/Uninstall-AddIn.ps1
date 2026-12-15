<#
.SYNOPSIS
  Gỡ Kickstart Inventor Add-in (bundle và/hoặc Addins folder).
#>
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'

$bundle = Join-Path $env:ProgramData 'Autodesk\ApplicationPlugins\KickstartInventor.bundle'
if (Test-Path $bundle) {
    Remove-Item $bundle -Recurse -Force
    Write-Host "Đã xóa $bundle" -ForegroundColor Green
}

$addins = Join-Path $env:ProgramData 'Autodesk\Inventor 2026\Addins'
$addinFile = Join-Path $addins 'KickstartInventor.addin'
$addinDir = Join-Path $addins 'KickstartInventor'
if (Test-Path $addinFile) { Remove-Item $addinFile -Force; Write-Host "Đã xóa $addinFile" }
if (Test-Path $addinDir) { Remove-Item $addinDir -Recurse -Force; Write-Host "Đã xóa $addinDir" }

Write-Host "Gỡ cài đặt xong. Khởi động lại Inventor nếu đang mở." -ForegroundColor Yellow
