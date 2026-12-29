# Builds the Linux app into linux/app. The result runs on 64-bit Linux and needs no .NET there.
$ErrorActionPreference = 'Stop'
dotnet publish "$PSScriptRoot/TopNotch.Linux" -c Release -r linux-x64 --self-contained -o "$PSScriptRoot/app" -v q -nologo
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
Write-Host "Ready: $PSScriptRoot/app/topnotch"
