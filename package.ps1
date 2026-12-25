# Copies the built app to website\public\TopNotch-Setup.exe and writes its size, version and checksum into website\src\release.json.
# The app installs itself when "setup" is in its file name, so this one file is the whole download.
$ErrorActionPreference = 'Stop'
$app = "$PSScriptRoot\app\TopNotch.exe"
$setup = "$PSScriptRoot\website\public\TopNotch-Setup.exe"
Copy-Item $app $setup -Force
$hash = (Get-FileHash $setup -Algorithm SHA256).Hash.ToLower()
$size = [math]::Round((Get-Item $setup).Length / 1KB)
$version = (Get-Item $app).VersionInfo.FileVersion -replace '\.0$', ''
$json = "{ `"version`": `"$version`", `"size`": `"$size KB`", `"sha256`": `"$hash`" }"
[IO.File]::WriteAllText("$PSScriptRoot\website\src\release.json", $json)
Write-Host "Ready: $setup, $version, $size KB, $hash"
