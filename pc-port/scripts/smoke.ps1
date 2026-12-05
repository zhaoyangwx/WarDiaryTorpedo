$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/common.ps1"
Invoke-Dotnet build "$portRoot/src/Torpedo.Desktop" -c Release --nologo
Invoke-Dotnet "$portRoot/src/Torpedo.Desktop/bin/Release/net10.0-windows/Torpedo.Desktop.dll" --root $repoRoot --smoke
