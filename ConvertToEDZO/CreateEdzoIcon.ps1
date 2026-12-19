Add-Type -AssemblyName System.Drawing

function Create-EdzoIcon([int]$size) {
    $bmp = New-Object System.Drawing.Bitmap($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
    $g.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAliasGridFit
    $g.Clear([System.Drawing.Color]::Transparent)

    $pad = [float]($size * 0.04)
    $rs = [float]($size - ($pad * 2))
    $d = [float]($size * 0.48)
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $path.AddArc($pad, $pad, $d, $d, 180, 90)
    $path.AddArc($pad + $rs - $d, $pad, $d, $d, 270, 90)
    $path.AddArc($pad + $rs - $d, $pad + $rs - $d, $d, $d, 0, 90)
    $path.AddArc($pad, $pad + $rs - $d, $d, $d, 90, 90)
    $path.CloseFigure()

    $rect = New-Object System.Drawing.RectangleF($pad, $pad, $rs, $rs)
    $grad = New-Object System.Drawing.Drawing2D.LinearGradientBrush($rect, [System.Drawing.Color]::FromArgb(255, 225, 29, 72), [System.Drawing.Color]::FromArgb(255, 79, 70, 229), 45.0)
    $g.FillPath($grad, $path)
    $pen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(100, 255, 255, 255), [Math]::Max(1.0, $size * 0.03))
    $g.DrawPath($pen, $path)

    $p1 = New-Object System.Drawing.PointF([float]($size * 0.40), [float]($size * 0.18))
    $p2 = New-Object System.Drawing.PointF([float]($size * 0.40), [float]($size * 0.46))
    $p3 = New-Object System.Drawing.PointF([float]($size * 0.66), [float]($size * 0.32))
    $g.FillPolygon([System.Drawing.Brushes]::White, @($p1, $p2, $p3))

    $font = New-Object System.Drawing.Font("Segoe UI", [float]($size * 0.23), [System.Drawing.FontStyle]::Bold, [System.Drawing.GraphicsUnit]::Pixel)
    $sf = New-Object System.Drawing.StringFormat
    $sf.Alignment = [System.Drawing.StringAlignment]::Center
    $sf.LineAlignment = [System.Drawing.StringAlignment]::Center
    $tr = New-Object System.Drawing.RectangleF(0, [float]($size * 0.50), [float]$size, [float]($size * 0.40))
    $g.DrawString("EDZO", $font, [System.Drawing.Brushes]::White, $tr, $sf)
    $g.Dispose()
    return $bmp
}

$sizes = @(256, 64, 48, 32, 16)
$pngs = @()
foreach ($s in $sizes) {
    $b = Create-EdzoIcon $s
    $ms = New-Object System.IO.MemoryStream
    $b.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $pngs += ,($ms.ToArray())
    $ms.Dispose(); $b.Dispose()
}

$icoPath = Join-Path $PSScriptRoot "app_edzo.ico"
$fs = [System.IO.File]::Create($icoPath)
$bw = New-Object System.IO.BinaryWriter($fs)
$bw.Write([UInt16]0); $bw.Write([UInt16]1); $bw.Write([UInt16]$sizes.Count)
$offset = 6 + (16 * $sizes.Count)
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $dim = if ($sizes[$i] -ge 256) { [byte]0 } else { [byte]$sizes[$i] }
    $bw.Write($dim); $bw.Write($dim); $bw.Write([byte]0); $bw.Write([byte]0)
    $bw.Write([UInt16]1); $bw.Write([UInt16]32)
    $bw.Write([UInt32]$pngs[$i].Length); $bw.Write([UInt32]$offset)
    $offset += $pngs[$i].Length
}
foreach ($p in $pngs) { $bw.Write($p) }
$bw.Close(); $fs.Close()
