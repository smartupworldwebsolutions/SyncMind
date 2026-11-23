<#
 Builds SyncMind as an MSIX. Run from the repo folder in PowerShell:
   .\Packaging\build-msix.ps1                      -> signed TEST package, installs it, ready for WACK
   .\Packaging\build-msix.ps1 -Store -IdentityName "<Name from Partner Center>" `
        -Publisher "CN=<Publisher from Partner Center>" -PublisherDisplayName "<Display name>"
                                                    -> UNSIGNED package to upload to Partner Center (Store signs it)
 Needs: .NET 10 SDK and the Windows 10/11 SDK (makeappx.exe, signtool.exe). Test install needs an Administrator PowerShell.
#>
param(
  [string]$IdentityName = "Smartupworld.SyncMind",
  [string]$Publisher = "CN=A10ED12C-0499-4FBE-8193-87C74DAFC0BB",
  [string]$PublisherDisplayName = "Smartupworld",
  [string]$Version = "1.0.0.0",
  [switch]$Store,
  [switch]$NoInstall   # sign the test package but do not install it (used by the GitHub build)
)
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$out  = Join-Path $root "dist"
$layout = Join-Path $out "layout"
Remove-Item $out -Recurse -Force -ErrorAction SilentlyContinue
New-Item $layout -ItemType Directory | Out-Null

function Find-SdkTool($name) {
  $hit = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin" -Recurse -Filter $name -ErrorAction SilentlyContinue |
         Where-Object { $_.FullName -match "\\x64\\" } | Sort-Object FullName -Descending | Select-Object -First 1
  if (-not $hit) { throw "$name not found. Install the 'Windows 10/11 SDK' (via Visual Studio Installer or https://aka.ms/windowssdk)." }
  $hit.FullName
}
$makeappx = Find-SdkTool "makeappx.exe"

Write-Host "1/4 Publishing (self-contained, win-x64)..."
dotnet publish "$root\SyncMind.csproj" -c Release -r win-x64 --self-contained true -o $layout
if ($LASTEXITCODE -ne 0) { throw "publish failed" }

# App-local Visual C++ runtime (needed by the ONNX engine). A clean PC may not have it; copying these next to the exe means nothing extra to install.
foreach ($d in "vcruntime140.dll","vcruntime140_1.dll","msvcp140.dll","msvcp140_1.dll") {
  $src = Join-Path $env:windir "System32\$d"
  if (Test-Path $src) { Copy-Item $src $layout -Force } else { Write-Warning "$d not found on this build PC" }
}

Write-Host "2/4 Writing manifest..."
$m = Get-Content "$PSScriptRoot\AppxManifest.xml" -Raw
$m = $m.Replace("{{IDENTITY_NAME}}",$IdentityName).Replace("{{PUBLISHER}}",$Publisher).Replace("{{VERSION}}",$Version).Replace("{{PUBLISHER_DISPLAY_NAME}}",$PublisherDisplayName)
Set-Content "$layout\AppxManifest.xml" $m -Encoding UTF8
foreach ($f in "Square44x44Logo","Square150x150Logo","Wide310x150Logo","StoreLogo") {
  if (-not (Test-Path "$layout\Assets\$f.png") -and -not (Test-Path "$layout\Assets\$f.scale-200.png")) { throw "Missing asset $f" }
}

Write-Host "3/4 Packing..."
$msix = Join-Path $out "SyncMind_$Version.msix"
& $makeappx pack /d $layout /p $msix /o
if ($LASTEXITCODE -ne 0) { throw "makeappx failed" }

if ($Store) {
  Write-Host "`nDONE (unsigned, for Partner Center): $msix"
  return
}

Write-Host "4/4 Signing with a local test certificate and installing..."
$signtool = Find-SdkTool "signtool.exe"
$cert = New-SelfSignedCertificate -Type Custom -Subject $Publisher -KeyUsage DigitalSignature -FriendlyName "SyncMind test" `
        -CertStoreLocation "Cert:\CurrentUser\My" -TextExtension @("2.5.29.37={text}1.3.6.1.5.5.7.3.3","2.5.29.19={text}")
$cer = Join-Path $out "SyncMindTest.cer"
Export-Certificate -Cert $cert -FilePath $cer | Out-Null
Import-Certificate -FilePath $cer -CertStoreLocation "Cert:\LocalMachine\TrustedPeople" | Out-Null
& $signtool sign /fd SHA256 /sha1 $cert.Thumbprint $msix
if ($LASTEXITCODE -ne 0) { throw "signtool failed" }
if ($NoInstall) { Write-Host "`nDONE (signed test package, not installed): $msix"; return }
Add-AppxPackage -Path $msix
Write-Host "`nINSTALLED. Start 'SyncMind' from the Start menu and check it runs."
Write-Host "Then run WACK:  & `"${env:ProgramFiles(x86)}\Windows Kits\10\App Certification Kit\appcert.exe`"  (choose 'Validate Microsoft Store App', pick SyncMind)"
