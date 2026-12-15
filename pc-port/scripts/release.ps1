param([Parameter(Mandatory)][ValidateSet('Increment', 'Publish')][string]$Action)
$ErrorActionPreference = 'Stop'
$portRoot = Split-Path $PSScriptRoot -Parent
$props = Join-Path $portRoot 'Directory.Build.props'
$text = [IO.File]::ReadAllText($props)
$version = [string]([xml]$text).Project.PropertyGroup.Version
if ($version -notmatch '\A[0-9]+\.[0-9]+\.[0-9]+\z') { throw "版本号格式错误：$version" }

if ($Action -eq 'Increment') {
    $v = [version]$version
    $next = "$($v.Major).$($v.Minor).$($v.Build + 1)"
    $updated = $text.Replace("<Version>$version</Version>", "<Version>$next</Version>")
    if ($updated -eq $text) { throw '未找到可修改的 Version 元素。' }
    [IO.File]::WriteAllText($props, $updated, [Text.UTF8Encoding]::new($false))
    Write-Host "版本号已更新：$version -> $next"
    return
}

. "$PSScriptRoot/common.ps1"
$root = [IO.Directory]::CreateDirectory((Join-Path $repoRoot 'release')).FullName
$target = Join-Path $root "v$version"
$stage = Join-Path $root ('.publish-' + [guid]::NewGuid().ToString('N'))
function Assert-ReleaseDirectory([string]$Path) {
    $item = Get-Item -LiteralPath $Path -Force
    if (!$item.PSIsContainer -or ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        throw "拒绝替换链接或非目录路径：$Path"
    }
}
Assert-ReleaseDirectory $root
$jar = @(Get-ChildItem -LiteralPath "$repoRoot/prototype" -File -Filter '*.jar')
if ($jar.Count -ne 1) { throw 'prototype 目录中应有一个原版 JAR。' }
try {
    # 使用系统 Windows Desktop Runtime，保留精简版的根目录启动方式。
    Invoke-Dotnet publish "$portRoot/src/Torpedo.Desktop" -c Release --nologo --self-contained false -o $stage
    if (!(Test-Path -LiteralPath "$stage/Torpedo.Desktop.exe" -PathType Leaf)) { throw '未生成游戏程序。' }
    [IO.Directory]::CreateDirectory("$stage/prototype") | Out-Null
    [IO.Directory]::CreateDirectory("$stage/pc-port/content") | Out-Null
    Copy-Item -LiteralPath $jar[0].FullName -Destination "$stage/prototype"
    Copy-Item -LiteralPath "$portRoot/content/original" -Destination "$stage/pc-port/content" -Recurse -Force
    Copy-Item -LiteralPath "$portRoot/user-data" -Destination "$stage/pc-port" -Recurse -Force
    Copy-Item -LiteralPath "$portRoot/关卡编辑器说明.md" -Destination $stage
    if (Test-Path -LiteralPath $target) {
        Assert-ReleaseDirectory $target
        $resolved = (Resolve-Path -LiteralPath $target).ProviderPath
        if ($resolved -ne $target -or [IO.Path]::GetDirectoryName($resolved) -ne $root) { throw "发布路径异常：$resolved" }
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }
    [IO.Directory]::Move($stage, $target)
    Write-Host "发布完成：$target"
} finally {
    if (Test-Path -LiteralPath $stage) {
        Assert-ReleaseDirectory $stage
        if ((Resolve-Path -LiteralPath $stage).ProviderPath -eq $stage -and [IO.Path]::GetDirectoryName($stage) -eq $root) {
            Remove-Item -LiteralPath $stage -Recurse -Force
        }
    }
}
