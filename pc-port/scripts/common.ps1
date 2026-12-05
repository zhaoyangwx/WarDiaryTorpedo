$ErrorActionPreference = 'Stop'
$portRoot = Split-Path $PSScriptRoot -Parent
$repoRoot = Split-Path $portRoot -Parent
$candidates = @(
    (Join-Path $repoRoot 'work/tools/dotnet10/dotnet.exe'),
    (Join-Path (Split-Path $repoRoot -Parent) 'jijiaGame/work/tools/dotnet10/dotnet.exe'),
    'dotnet'
)
$dotnet = $null
foreach ($candidate in $candidates) {
    if ($candidate -ne 'dotnet' -and !(Test-Path -LiteralPath $candidate)) { continue }
    $sdkList = & $candidate --list-sdks 2>$null
    if ($sdkList -match '^10\.') { $dotnet = $candidate; break }
}
if (!$dotnet) { throw 'The .NET 10 SDK is required. Install it and retry.' }
$env:DOTNET_CLI_HOME = Join-Path $portRoot '.local/dotnet-home'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_NOLOGO = '1'
$env:DOTNET_ADD_GLOBAL_TOOLS_TO_PATH = '0'
function Invoke-Dotnet {
    & $dotnet @args
    if ($LASTEXITCODE -ne 0) { throw "dotnet command failed: $LASTEXITCODE" }
}
