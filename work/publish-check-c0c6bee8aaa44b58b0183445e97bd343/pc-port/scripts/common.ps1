$portRoot = Split-Path $PSScriptRoot -Parent
$repoRoot = Split-Path $portRoot -Parent
function Invoke-Dotnet {
  [IO.Directory]::CreateDirectory($stage)|Out-Null
  [IO.File]::WriteAllText("$stage/Torpedo.Desktop.exe","new")
}
