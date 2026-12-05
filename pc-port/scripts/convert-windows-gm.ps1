param([string]$Source = "$env:WINDIR/System32/drivers/gm.dls")
$ErrorActionPreference = 'Stop'
$repo = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$modules = Join-Path $repo 'work/dls-converter/node_modules'
foreach ($name in @('spessasynth_core', 'fflate', 'stb-vorbis')) {
    $target = Join-Path $modules $name
    New-Item -ItemType Directory -Force $target | Out-Null
    tar -xf (Join-Path $repo "pc-port/vendor/dls-converter/$name.tgz") -C $target --strip-components=1
    if ($LASTEXITCODE -ne 0) { throw "Unable to extract $name" }
}
node (Join-Path $PSScriptRoot 'convert-windows-gm.mjs') $Source
if ($LASTEXITCODE -ne 0) { throw 'DLS conversion failed.' }
