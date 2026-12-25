# Builds the app into .\app. Needs the .NET SDK. Running the app needs nothing.
$ErrorActionPreference = 'Stop'
dotnet build "$PSScriptRoot\src\TopNotch" -c Release -v q -nologo
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
New-Item -ItemType Directory -Force "$PSScriptRoot\app" | Out-Null
Copy-Item "$PSScriptRoot\src\TopNotch\bin\Release\net48\TopNotch.exe" "$PSScriptRoot\app" -Force
Write-Host "Ready: $PSScriptRoot\app\TopNotch.exe"
