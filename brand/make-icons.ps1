# Builds netto.ico, the in-app PNG and the setup wizard images from netto-logo.svg.
# After changing the logo: powershell -ExecutionPolicy Bypass -File brand\make-icons.ps1
param([string]$PreviewDir)   # optional: also write preview PNGs there
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$brand = $PSScriptRoot
$installer = Join-Path (Split-Path $brand) 'installer'
[xml]$svg = Get-Content (Join-Path $brand 'netto-logo.svg') -Raw -Encoding UTF8
[xml]$props = Get-Content (Join-Path (Split-Path $brand) 'Directory.Build.props') -Raw -Encoding UTF8
$name = "$($props.Project.PropertyGroup.Product)".Trim()
$subtitle = "$($props.Project.PropertyGroup.Description)".Trim()

function Color($hex) { [System.Drawing.ColorTranslator]::FromHtml($hex) }
$gradients = @{}
foreach ($g in $svg.svg.defs.linearGradient) { $gradients[$g.id] = @($g.stop[0].'stop-color', $g.stop[1].'stop-color') }
$background = $svg.svg.rect[0]
$gold = $svg.svg.rect[1]
$bars = @($svg.svg.g.rect)
$cream = Color $svg.svg.g.fill

function RoundRect([single]$x, [single]$y, [single]$w, [single]$h, [single]$r) {
    $p = New-Object System.Drawing.Drawing2D.GraphicsPath
    if ($r -le 0) { $p.AddRectangle((New-Object System.Drawing.RectangleF $x, $y, $w, $h)); return $p }
    $d = 2 * $r
    $p.AddArc($x, $y, $d, $d, 180, 90); $p.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $p.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90); $p.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $p.CloseFigure(); return $p
}
function Gradient($id, [single]$x, [single]$y, [single]$w, [single]$h, [bool]$diagonal) {
    $a = New-Object System.Drawing.PointF $x, $y
    $b = if ($diagonal) { New-Object System.Drawing.PointF ($x + $w), ($y + $h) } else { New-Object System.Drawing.PointF ($x + $w), $y }
    $f = New-Object System.Drawing.Drawing2D.LinearGradientBrush $a, $b, (Color $gradients[$id][0]), (Color $gradients[$id][1])
    $f.WrapMode = 'TileFlipXY'; return $f
}

# 16-32 px: bars are hand-snapped to the pixel grid (x, width). Same order as in the SVG; gold is last.
$small = @{
    16 = @{ H = 1; Rows = 3, 5, 7, 9, 11;  X = @((4,3), (10,2), (4,4), (10,2), (4,2), (10,2), (4,2), (8,4), (4,2), (9,3)); Gold = @(7,2) }
    20 = @{ H = 2; Rows = 3, 6, 9, 12, 15; X = @((4,4), (13,3), (4,6), (13,3), (4,3), (13,3), (4,3), (10,6), (4,3), (12,4)); Gold = @(8,4) }
    24 = @{ H = 2; Rows = 5, 8, 11, 14, 17; X = @((6,4), (15,3), (6,6), (15,3), (6,3), (15,3), (6,3), (12,6), (6,3), (14,4)); Gold = @(10,4) }
    32 = @{ H = 3; Rows = 7, 11, 15, 19, 23; X = @((8,5), (20,4), (8,8), (20,4), (8,4), (20,4), (8,4), (16,8), (8,4), (19,5)); Gold = @(14,4) }
}

function Render([int]$size) {
    $image = New-Object System.Drawing.Bitmap $size, $size, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($image)
    $g.SmoothingMode = 'AntiAlias'; $g.PixelOffsetMode = 'HighQuality'
    $f = [single]($size / 256.0)
    $g.FillPath((Gradient 'zemin' 0 0 $size $size $true), (RoundRect 0 0 $size $size ([single]$background.rx * $f)))
    $brush = New-Object System.Drawing.SolidBrush $cream
    if ($small.ContainsKey($size)) {
        $k = $small[$size]
        $g.SmoothingMode = 'None'; $g.PixelOffsetMode = 'Half'
        for ($i = 0; $i -lt $bars.Count; $i++) {
            $y = $k.Rows[[math]::Floor($i / 2)]
            $g.FillRectangle($brush, $k.X[$i][0], $y, $k.X[$i][1], $k.H)
        }
        $goldBrush = New-Object System.Drawing.SolidBrush (Color '#DDBB76')
        $g.FillRectangle($goldBrush, $k.Gold[0], $k.Rows[2], $k.Gold[1], $k.H)
    } else {
        foreach ($c in $bars) {
            $g.FillPath($brush, (RoundRect ([single]$c.x * $f) ([single]$c.y * $f) ([single]$c.width * $f) ([single]$c.height * $f) ([single]$c.rx * $f)))
        }
        $x = [single]$gold.x * $f; $y = [single]$gold.y * $f; $w = [single]$gold.width * $f; $h = [single]$gold.height * $o
        $g.FillPath((Gradient 'altin' $x $y $w $h $false), (RoundRect $x $y $w $h ([single]$gold.rx * $f)))
    }
    $g.Dispose(); return $image
}

function PngBytes($image) {
    $m = New-Object System.IO.MemoryStream
    $image.Save($m, [System.Drawing.Imaging.ImageFormat]::Png); return ,$m.ToArray()
}
function DibBytes($image) {   # 32-bit BMP frame: header + bottom-up BGRA + empty mask
    $n = $image.Width
    $m = New-Object System.IO.MemoryStream
    $y = New-Object System.IO.BinaryWriter $m
    $y.Write([int]40); $y.Write([int]$n); $y.Write([int](2 * $n)); $y.Write([int16]1); $y.Write([int16]32)
    foreach ($i in 1..6) { $y.Write([int]0) }
    for ($s = $n - 1; $s -ge 0; $s--) { for ($x = 0; $x -lt $n; $x++) { $y.Write([int]$image.GetPixel($x, $s).ToArgb()) } }
    $y.Write((New-Object byte[] ([int]([math]::Floor(($n + 31) / 32) * 4 * $n))))
    $y.Flush(); return ,$m.ToArray()
}

$sizes = 16, 20, 24, 32, 48, 64, 128, 256
$frames = foreach ($b in $sizes) { $r = Render $b; if ($b -ge 128) { ,(PngBytes $r) } else { ,(DibBytes $r) }; $r.Dispose() }
$stream = [System.IO.File]::Create((Join-Path $brand 'netto.ico'))
$y = New-Object System.IO.BinaryWriter $stream
$y.Write([int16]0); $y.Write([int16]1); $y.Write([int16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $b = $sizes[$i] % 256
    $y.Write([byte]$b); $y.Write([byte]$b); $y.Write([byte]0); $y.Write([byte]0); $y.Write([int16]1); $y.Write([int16]32)
    $y.Write([int]$frames[$i].Length); $y.Write([int]$offset); $offset += $frames[$i].Length
}
foreach ($v in $frames) { $y.Write([byte[]]$v) }
$y.Close()

$r = Render 256; $r.Save((Join-Path $brand 'netto-logo-256.png')); $r.Dispose()

function Wizard([int]$w, [int]$h, [string]$file, [bool]$withText) {
    $image = New-Object System.Drawing.Bitmap $w, $h, ([System.Drawing.Imaging.PixelFormat]::Format24bppRgb)
    $g = [System.Drawing.Graphics]::FromImage($image)
    $g.SmoothingMode = 'AntiAlias'; $g.InterpolationMode = 'HighQualityBicubic'; $g.TextRenderingHint = 'AntiAliasGridFit'
    if ($withText) {
        $g.Clear((Color '#0F3F3E'))
        $logo = Render 256; $g.DrawImage($logo, [int](($w - 160) / 2), 150, 160, 160); $logo.Dispose()
        $center = New-Object System.Drawing.StringFormat; $center.Alignment = 'Center'
        $g.DrawString($name, (New-Object System.Drawing.Font 'Segoe UI Semibold', 40, 'Regular', 'Pixel'), (New-Object System.Drawing.SolidBrush (Color '#F6F1E6')), [single]($w / 2), 335, $center)
        $g.FillRectangle((New-Object System.Drawing.SolidBrush (Color '#C99A4B')), [int](($w - 40) / 2), 396, 40, 2)
        $g.DrawString($subtitle, (New-Object System.Drawing.Font 'Segoe UI', 18, 'Regular', 'Pixel'), (New-Object System.Drawing.SolidBrush (Color '#C9D6D3')), [single]($w / 2), 412, $center)
    } else {
        $g.Clear([System.Drawing.Color]::White)
        $logo = Render $w; $g.DrawImage($logo, 0, 0, $w, $h); $logo.Dispose()
    }
    $g.Dispose(); $image.Save((Join-Path $installer $file), [System.Drawing.Imaging.ImageFormat]::Bmp); $image.Dispose()
}
Wizard 328 628 'wizard-large.bmp' $true
Wizard 110 110 'wizard-small.bmp' $false

if ($PreviewDir) {
    New-Item -ItemType Directory -Force $PreviewDir | Out-Null
    foreach ($b in 16, 20, 24, 32, 256) { $r = Render $b; $r.Save((Join-Path $PreviewDir "icon-$b.png")); $r.Dispose() }
    # Enlarged (nearest neighbour) strip to inspect the small sizes
    $strip = New-Object System.Drawing.Bitmap 1070, 256
    $g = [System.Drawing.Graphics]::FromImage($strip); $g.Clear([System.Drawing.Color]::White)
    $g.InterpolationMode = 'NearestNeighbor'; $g.PixelOffsetMode = 'Half'; $x = 0
    foreach ($b in 16, 20, 24, 32) { $r = Render $b; $g.DrawImage($r, $x, 0, 256, 256); $x += 270; $r.Dispose() }
    $g.Dispose(); $strip.Save((Join-Path $PreviewDir 'icon-small-zoomed.png')); $strip.Dispose()
}
Write-Host "Icons and images written."
