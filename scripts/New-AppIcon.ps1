# Vector-drawn, multi-resolution Windows icon. No external packages required.
Add-Type -AssemblyName System.Drawing
$assetDirectory = Join-Path $PSScriptRoot '..\Assets'
$sizes = @(16, 24, 32, 48, 64, 128, 256)
$frames = @()
foreach ($size in $sizes) {
    $canvas = [System.Drawing.Bitmap]::new(1024, 1024)
    $graphics = [System.Drawing.Graphics]::FromImage($canvas)
    $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $graphics.ScaleTransform(4, 4)
    $path = [System.Drawing.Drawing2D.GraphicsPath]::new()
    $path.AddArc(8, 8, 64, 64, 180, 90)
    $path.AddArc(184, 8, 64, 64, 270, 90)
    $path.AddArc(184, 184, 64, 64, 0, 90)
    $path.AddArc(8, 184, 64, 64, 90, 90)
    $path.CloseFigure()
    $brush = [System.Drawing.Drawing2D.LinearGradientBrush]::new(
        [System.Drawing.Point]::new(0, 0), [System.Drawing.Point]::new(256, 256),
        [System.Drawing.Color]::FromArgb(29, 92, 190), [System.Drawing.Color]::FromArgb(14, 34, 75))
    $graphics.FillPath($brush, $path)
    # Opposing arrows with terminal nodes: a clear network-switching symbol.
    $white = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::White)
    $cyan = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(66, 221, 226))
    $upper = [System.Drawing.PointF[]]@(
        [System.Drawing.PointF]::new(65, 73), [System.Drawing.PointF]::new(156, 73),
        [System.Drawing.PointF]::new(156, 49), [System.Drawing.PointF]::new(208, 91),
        [System.Drawing.PointF]::new(156, 133), [System.Drawing.PointF]::new(156, 109),
        [System.Drawing.PointF]::new(65, 109))
    $lower = [System.Drawing.PointF[]]@(
        [System.Drawing.PointF]::new(191, 147), [System.Drawing.PointF]::new(100, 147),
        [System.Drawing.PointF]::new(100, 123), [System.Drawing.PointF]::new(48, 165),
        [System.Drawing.PointF]::new(100, 207), [System.Drawing.PointF]::new(100, 183),
        [System.Drawing.PointF]::new(191, 183))
    $graphics.FillPolygon($white, $upper)
    $graphics.FillEllipse($white, 45, 73, 36, 36)
    $graphics.FillPolygon($cyan, $lower)
    $graphics.FillEllipse($cyan, 173, 147, 36, 36)
    $bitmap = [System.Drawing.Bitmap]::new($size, $size)
    $scaled = [System.Drawing.Graphics]::FromImage($bitmap)
    $scaled.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $scaled.DrawImage($canvas, 0, 0, $size, $size)
    $memory = [System.IO.MemoryStream]::new()
    $bitmap.Save($memory, [System.Drawing.Imaging.ImageFormat]::Png)
    $frames += ,$memory.ToArray()
    if ($size -eq 256) { $bitmap.Save((Join-Path $assetDirectory 'App.png'), [System.Drawing.Imaging.ImageFormat]::Png) }
    $memory.Dispose(); $scaled.Dispose(); $bitmap.Dispose()
    $white.Dispose(); $cyan.Dispose(); $brush.Dispose(); $path.Dispose(); $graphics.Dispose(); $canvas.Dispose()
}
$file = [System.IO.File]::Create((Join-Path $assetDirectory 'App.ico'))
$writer = [System.IO.BinaryWriter]::new($file)
try {
    $writer.Write([uint16]0); $writer.Write([uint16]1); $writer.Write([uint16]$sizes.Count)
    $offset = 6 + 16 * $sizes.Count
    for ($i = 0; $i -lt $sizes.Count; $i++) {
        $dimension = if ($sizes[$i] -eq 256) { 0 } else { $sizes[$i] }
        $writer.Write([byte]$dimension); $writer.Write([byte]$dimension)
        $writer.Write([byte]0); $writer.Write([byte]0)
        $writer.Write([uint16]1); $writer.Write([uint16]32)
        $writer.Write([uint32]$frames[$i].Length); $writer.Write([uint32]$offset)
        $offset += $frames[$i].Length
    }
    foreach ($frame in $frames) { $writer.Write([byte[]]$frame) }
} finally { $writer.Dispose(); $file.Dispose() }
