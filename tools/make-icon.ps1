# Generates Assets/app.ico (multi-size) and Assets/app-icon.png (256px) in a Fluent style.
# Usage: powershell -NoProfile -ExecutionPolicy Bypass -File tools\make-icon.ps1
Add-Type -AssemblyName System.Drawing
$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
$assets = Join-Path $root 'Assets'
$tmp = Join-Path ([System.IO.Path]::GetTempPath()) 'lbs-icon'
if (Test-Path $tmp) { Remove-Item $tmp -Recurse -Force }
New-Item -ItemType Directory -Path $tmp | Out-Null

function New-RoundedPath([single]$x, [single]$y, [single]$w, [single]$h, [single]$r) {
    $p = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = 2 * $r
    $p.AddArc($x, $y, $d, $d, 180, 90)
    $p.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $p.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $p.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $p.CloseFigure()
    return $p
}

function Render-Icon([int]$size, [string]$outPath) {
    $scale = 4
    $s = [single]($size * $scale)
    $bmp = New-Object System.Drawing.Bitmap($s, $s, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
    $g.Clear([System.Drawing.Color]::Transparent)

    $pad = $s * 0.055
    $tile = New-RoundedPath $pad $pad ($s - 2 * $pad) ($s - 2 * $pad) (($s - 2 * $pad) * 0.225)

    $c1 = [System.Drawing.Color]::FromArgb(255, 108, 196, 255)
    $c2 = [System.Drawing.Color]::FromArgb(255, 30, 140, 240)
    $c3 = [System.Drawing.Color]::FromArgb(255, 0, 87, 184)
    $rect = New-Object System.Drawing.RectangleF($pad, $pad, ($s - 2 * $pad), ($s - 2 * $pad))
    $brush = New-Object System.Drawing.Drawing2D.LinearGradientBrush($rect, $c1, $c3, 90)
    $blend = New-Object System.Drawing.Drawing2D.ColorBlend(3)
    $blend.Colors = @($c1, $c2, $c3)
    $blend.Positions = @([single]0, [single]0.55, [single]1)
    $brush.InterpolationColors = $blend
    $g.FillPath($brush, $tile)

    $hlRect = New-Object System.Drawing.RectangleF($pad, $pad, ($s - 2 * $pad), (($s - 2 * $pad) * 0.55))
    $hl = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        $hlRect,
        [System.Drawing.Color]::FromArgb(66, 255, 255, 255),
        [System.Drawing.Color]::FromArgb(0, 255, 255, 255),
        90)
    $g.SetClip($tile)
    $g.FillRectangle($hl, $hlRect)
    $g.ResetClip()

    $rim = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(82, 255, 255, 255), ($s * 0.008))
    $g.DrawPath($rim, $tile)

    $small = $size -le 32
    $tiny = $size -le 24
    $state = $g.Save()
    if ($small) {
        $zoom = if ($tiny) { 1.42 } else { 1.20 }
        $g.TranslateTransform(($s * 0.5) + ($s * 0.05), ($s * 0.5))
        $g.ScaleTransform($zoom, $zoom)
        $g.TranslateTransform(-$s * 0.5, -$s * 0.5)
    }

    $bw = $s * 0.150
    $bh = $s * 0.300
    $bx = $s * 0.300
    $by = $s * 0.350
    $body = New-RoundedPath $bx $by $bw $bh ($bw * 0.42)

    $cone = New-Object System.Drawing.Drawing2D.GraphicsPath
    $cone.AddPolygon([System.Drawing.PointF[]]@(
        [System.Drawing.PointF]::new(($bx + $bw - ($s * 0.012)), ($s * 0.452)),
        [System.Drawing.PointF]::new(($s * 0.588), ($s * 0.352)),
        [System.Drawing.PointF]::new(($s * 0.588), ($s * 0.648)),
        [System.Drawing.PointF]::new(($bx + $bw - ($s * 0.012)), ($s * 0.548))
    ))

    $white = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::White)
    if (-not $tiny) {
        $shadow = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(38, 0, 0, 0))
        $g.TranslateTransform(0, $s * 0.012)
        $g.FillPath($shadow, $body)
        $g.FillPath($shadow, $cone)
        $g.ResetTransform()
    }
    $g.FillPath($white, $body)
    $g.FillPath($white, $cone)

    if (-not $small) {
        $p1 = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(205, 255, 255, 255), ($s * 0.046))
        $p1.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
        $p1.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
        $p2 = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(150, 255, 255, 255), ($s * 0.033))
        $p2.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
        $p2.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
        $cx = $s * 0.620
        $cy = $s * 0.5
        $r1 = $s * 0.088
        $r2 = $s * 0.140
        $g.DrawArc($p1, ($cx - $r1), ($cy - $r1), (2 * $r1), (2 * $r1), -55, 110)
        $g.DrawArc($p2, ($cx - $r2), ($cy - $r2), (2 * $r2), (2 * $r2), -58, 116)
    }
    $g.Restore($state)
    $g.Dispose()

    $out = New-Object System.Drawing.Bitmap($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $og = [System.Drawing.Graphics]::FromImage($out)
    $og.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $og.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $og.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
    $og.DrawImage($bmp, (New-Object System.Drawing.Rectangle(0, 0, $size, $size)))
    $og.Dispose()
    $bmp.Dispose()
    $out.Save($outPath, [System.Drawing.Imaging.ImageFormat]::Png)
    $out.Dispose()
}

$sizes = @(16, 20, 24, 32, 40, 48, 64, 96, 128, 256)
$pngs = @{}
foreach ($size in $sizes) {
    $path = Join-Path $tmp "icon-$size.png"
    Render-Icon $size $path
    $pngs[$size] = [System.IO.File]::ReadAllBytes($path)
}

$icoPath = Join-Path $assets 'app.ico'
$fs = [System.IO.File]::Create($icoPath)
$writer = New-Object System.IO.BinaryWriter($fs)
$writer.Write([uint16]0)
$writer.Write([uint16]1)
$writer.Write([uint16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
foreach ($size in $sizes) {
    $dim = if ($size -ge 256) { 0 } else { $size }
    $writer.Write([byte]$dim)
    $writer.Write([byte]$dim)
    $writer.Write([byte]0)
    $writer.Write([byte]0)
    $writer.Write([uint16]1)
    $writer.Write([uint16]32)
    $writer.Write([uint32]$pngs[$size].Length)
    $writer.Write([uint32]$offset)
    $offset += $pngs[$size].Length
}
foreach ($size in $sizes) { $writer.Write($pngs[$size]) }
$writer.Close()

Copy-Item (Join-Path $tmp 'icon-256.png') (Join-Path $assets 'app-icon.png') -Force
Remove-Item $tmp -Recurse -Force

Write-Output ("wrote {0} ({1} bytes) and app-icon.png" -f $icoPath, (Get-Item $icoPath).Length)
