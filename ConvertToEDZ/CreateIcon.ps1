Add-Type -AssemblyName System.Drawing

function Create-IconBitmap([int]$size) {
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
    $grad = New-Object System.Drawing.Drawing2D.LinearGradientBrush($rect, [System.Drawing.Color]::FromArgb(255, 244, 63, 94), [System.Drawing.Color]::FromArgb(255, 159, 18, 57), 45.0)
    $g.FillPath($grad, $path)
    $pen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(90, 255, 255, 255), [Math]::Max(1.0, $size * 0.03))
    $g.DrawPath($pen, $path)

    $docW = [float]($size * 0.34); $docH = [float]($size * 0.30)
    $docX = [float](($size - $docW) / 2.0); $docY = [float]($size * 0.16)
    $g.FillRectangle((New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(240, 255, 255, 255))), $docX, $docY, $docW, $docH)

    $arrow = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 190, 18, 60), [Math]::Max(1.5, $size * 0.045))
    $arrow.EndCap = [System.Drawing.Drawing2D.LineCap]::ArrowAnchor
    $ay = $docY + ($docH * 0.5)
    $g.DrawLine($arrow, $docX + ($docW * 0.2), $ay, $docX + ($docW * 0.82), $ay)

    $font = New-Object System.Drawing.Font("Segoe UI", [float]($size * 0.27), [System.Drawing.FontStyle]::Bold, [System.Drawing.GraphicsUnit]::Pixel)
    $sf = New-Object System.Drawing.StringFormat
    $sf.Alignment = [System.Drawing.StringAlignment]::Center
    $sf.LineAlignment = [System.Drawing.StringAlignment]::Center
    $tr = New-Object System.Drawing.RectangleF(0, [float]($size * 0.48), [float]$size, [float]($size * 0.42))
    $g.DrawString("EDZ", $font, [System.Drawing.Brushes]::White, $tr, $sf)
    $g.Dispose()
    return $bmp
}

$sizes = @(256, 64, 48, 32, 16)
$pngs = @()
foreach ($s in $sizes) {
    $b = Create-IconBitmap $s
    $ms = New-Object System.IO.MemoryStream
    $b.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $pngs += ,($ms.ToArray())
    $ms.Dispose(); $b.Dispose()
}

$icoPath = Join-Path $PSScriptRoot "app.ico"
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
