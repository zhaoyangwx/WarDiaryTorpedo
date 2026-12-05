$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/common.ps1"
$fixture = Join-Path $repoRoot ('work/regional-hunt-check-' + [guid]::NewGuid().ToString('N') + '.mission.json')
try {
    Invoke-Dotnet run --file "$portRoot/scripts/create-regional-hunt.cs" -- $repoRoot $fixture
    Invoke-Dotnet run --project "$portRoot/tests/Torpedo.Checks" -c Release -- --root $repoRoot --regional-fixture $fixture
} finally {
    if (Test-Path -LiteralPath $fixture) { Remove-Item -LiteralPath $fixture }
}
Invoke-Dotnet build "$portRoot/src/Torpedo.Desktop" -c Release --nologo
