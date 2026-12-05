$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$port = Split-Path $PSScriptRoot -Parent
$source = [System.Drawing.Bitmap]::new((Join-Path $port 'content/original/icon.png'))
$destination = Join-Path $port 'src/Torpedo.Desktop/Assets/Game.ico'
New-Item -ItemType Directory -Force (Split-Path $destination -Parent) | Out-Null
$frames = @()
try {
    foreach ($size in @(16, 24, 32, 48, 64, 128, 256)) {
        $bitmap = [System.Drawing.Bitmap]::new($size, $size)
        $g = [System.Drawing.Graphics]::FromImage($bitmap)
        $g.Clear([System.Drawing.Color]::Transparent)
        $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::NearestNeighbor
        $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::Half
        $g.DrawImage($source, [System.Drawing.Rectangle]::new(0,0,$size,$size),0,0,$source.Width,$source.Height,[System.Drawing.GraphicsUnit]::Pixel)
        $stream = [System.IO.MemoryStream]::new()
        $bitmap.Save($stream,[System.Drawing.Imaging.ImageFormat]::Png)
        $frames += @{ Size=$size; Bytes=$stream.ToArray() }
        $stream.Dispose(); $g.Dispose(); $bitmap.Dispose()
    }
    $writer = [System.IO.BinaryWriter]::new([System.IO.File]::Create($destination))
    try {
        $writer.Write([uint16]0); $writer.Write([uint16]1); $writer.Write([uint16]$frames.Count)
        $offset = 6 + 16 * $frames.Count
        foreach($frame in $frames) {
            $dimension = if($frame.Size -eq 256) { 0 } else { $frame.Size }
            $writer.Write([byte]$dimension); $writer.Write([byte]$dimension)
            $writer.Write([byte]0); $writer.Write([byte]0); $writer.Write([uint16]1); $writer.Write([uint16]32)
            $writer.Write([uint32]$frame.Bytes.Length); $writer.Write([uint32]$offset)
            $offset += $frame.Bytes.Length
        }
        foreach($frame in $frames) { $writer.Write([byte[]]$frame.Bytes) }
    } finally { $writer.Dispose() }
} finally { $source.Dispose() }
