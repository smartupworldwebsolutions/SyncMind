<#
 Builds the direct-download installer: dist\installer\OmniAIHub-Setup-<version>.exe
 Run from the repo folder:  .\Packaging\build-installer.ps1
 Needs: .NET 10 SDK and Inno Setup 6 (https://jrsoftware.org/isdl.php).
#>
param([string]$Version = "1.0.0")
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$pub  = Join-Path $root "dist\installer-publish"
$out  = Join-Path $root "dist\installer"
Remove-Item $pub, $out -Recurse -Force -ErrorAction SilentlyContinue

$iscc = @("${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe", "$env:ProgramFiles\Inno Setup 6\ISCC.exe", "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe") |
        Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $iscc) { throw "Inno Setup 6 not found. Install it from https://jrsoftware.org/isdl.php" }

Write-Host "1/2 Publishing (self-contained, win-x64)..."
dotnet publish "$root\OmniAIHub.csproj" -c Release -r win-x64 --self-contained true -o $pub
if ($LASTEXITCODE -ne 0) { throw "publish failed" }

Write-Host "2/2 Building installer..."
& $iscc "/DAppVersion=$Version" "/DSourceDir=$pub" "/DOutDir=$out" "$PSScriptRoot\installer.iss"
if ($LASTEXITCODE -ne 0) { throw "Inno Setup failed" }
Write-Host "`nDONE: $out\OmniAIHub-Setup-$Version.exe"
