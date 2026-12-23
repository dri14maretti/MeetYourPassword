# Redraws app.ico: a name badge whose content is a hidden password.
Add-Type -AssemblyName System.Drawing
$frames = foreach ($size in 16, 24, 32, 48, 64, 128, 256) {
    $bitmap = New-Object Drawing.Bitmap $size, $size
    $g = [Drawing.Graphics]::FromImage($bitmap)
    $g.SmoothingMode = 'AntiAlias'
    $u = $size / 32.0
    $path = New-Object Drawing.Drawing2D.GraphicsPath
    $d = 10 * $u; $w = 30 * $u; $h = 26 * $u; $x = 1 * $u; $y = 3 * $u
    $path.AddArc($x, $y, $d, $d, 180, 90)
    $path.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $path.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $path.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $path.CloseFigure()
    $g.FillPath((New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(43, 74, 203))), $path)
    $g.FillRectangle([Drawing.Brushes]::White, [single](3 * $u), [single](11 * $u), [single](26 * $u), [single](13 * $u))
    $ink = New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(27, 35, 64))
    foreach ($cx in 9, 16, 23) { $g.FillEllipse($ink, [single](($cx - 2.4) * $u), [single](15.1 * $u), [single](4.8 * $u), [single](4.8 * $u)) }
    $g.Dispose()
    $stream = New-Object IO.MemoryStream
    $bitmap.Save($stream, [Drawing.Imaging.ImageFormat]::Png)
    [pscustomobject]@{ Size = $size; Bytes = $stream.ToArray() }
}
$file = New-Object IO.MemoryStream
$writer = New-Object IO.BinaryWriter $file
$writer.Write([uint16]0); $writer.Write([uint16]1); $writer.Write([uint16]$frames.Count)
$offset = 6 + 16 * $frames.Count
foreach ($f in $frames) {
    $writer.Write([byte]($f.Size % 256)); $writer.Write([byte]($f.Size % 256)); $writer.Write([uint16]0)
    $writer.Write([uint16]1); $writer.Write([uint16]32); $writer.Write([uint32]$f.Bytes.Length); $writer.Write([uint32]$offset)
    $offset += $f.Bytes.Length
}
foreach ($f in $frames) { $writer.Write($f.Bytes) }
[IO.File]::WriteAllBytes((Join-Path $PSScriptRoot 'app.ico'), $file.ToArray())
