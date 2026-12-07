# make-icon.ps1
<#
.SYNOPSIS
Draws the application icon and writes it as src\Blackglass.Clip\app.ico.
The icon is a clipboard on dark glass: a pale steel board with a blue clip, and lines of text
drawn as shards of glass in the tones of the Blackglass mark.

.PARAMETER Preview
Also writes a 256 pixel PNG and a 16 pixel PNG beside the script's output, for looking at.
#>
param([string]$Preview)

Add-Type -AssemblyName System.Drawing
$ErrorActionPreference = 'Stop'

function New-RoundedPath([single]$x, [single]$y, [single]$w, [single]$h, [single]$r) {
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = $r * 2
    $path.AddArc($x, $y, $d, $d, 180, 90)
    $path.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $path.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $path.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $path.CloseFigure()
    $path
}

function New-Frame([int]$size) {
    $bitmap = New-Object System.Drawing.Bitmap($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bitmap)
    $g.SmoothingMode = 'AntiAlias'
    $g.PixelOffsetMode = 'HighQuality'
    $g.Clear([System.Drawing.Color]::Transparent)
    $s = $size / 64.0

    # The glass: a dark rounded square, slightly lighter at the top. Shared by every Blackglass app.
    $rect = New-Object System.Drawing.RectangleF((2 * $s), (2 * $s), (60 * $s), (60 * $s))
    $tile = New-RoundedPath (2 * $s) (2 * $s) (60 * $s) (60 * $s) (13 * $s)
    $fill = New-Object System.Drawing.Drawing2D.LinearGradientBrush($rect, [System.Drawing.Color]::FromArgb(255, 58, 61, 70), [System.Drawing.Color]::FromArgb(255, 16, 17, 20), 90.0)
    $g.FillPath($fill, $tile)
    $edge = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 86, 90, 102), [Math]::Max(1.0, 1.5 * $s))
    $g.DrawPath($edge, $tile)

    # The board: pale steel, as the lightest shard of the mark.
    $boardRect = New-Object System.Drawing.RectangleF((16 * $s), (14 * $s), (32 * $s), (38 * $s))
    $board = New-RoundedPath (16 * $s) (14 * $s) (32 * $s) (38 * $s) (4.5 * $s)
    $steel = New-Object System.Drawing.Drawing2D.LinearGradientBrush($boardRect, [System.Drawing.Color]::FromArgb(255, 244, 247, 252), [System.Drawing.Color]::FromArgb(255, 169, 184, 208), 90.0)
    $g.FillPath($steel, $board)

    # The clip at the top, in the accent blue.
    $clip = New-RoundedPath (24 * $s) (9.5 * $s) (16 * $s) (10 * $s) (3 * $s)
    $blue = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 76, 159, 255))
    $g.FillPath($blue, $clip)

    # Lines of text as shards with a slanted end. The smallest sizes get two thicker lines.
    if ($size -lt 24) {
        $rows = @(@{ Y = 26; Width = 20; H = 6 }, @{ Y = 38; Width = 13; H = 6 })
    } else {
        $rows = @(@{ Y = 25; Width = 22; H = 4.5 }, @{ Y = 33.5; Width = 15; H = 4.5 }, @{ Y = 42; Width = 19; H = 4.5 })
    }
    $tones = @(@(26, 86, 176), @(44, 123, 230), @(26, 86, 176))
    for ($i = 0; $i -lt $rows.Count; $i++) {
        $row = $rows[$i]
        $left = 21 * $s; $top = $row.Y * $s; $right = (21 + $row.Width) * $s; $bottom = ($row.Y + $row.H) * $s
        $shard = [System.Drawing.PointF[]]@(
            (New-Object System.Drawing.PointF($left, $top)),
            (New-Object System.Drawing.PointF(($right - $row.H * $s), $top)),
            (New-Object System.Drawing.PointF($right, $bottom)),
            (New-Object System.Drawing.PointF($left, $bottom)))
        $ink = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, $tones[$i][0], $tones[$i][1], $tones[$i][2]))
        $g.FillPolygon($ink, $shard)
    }

    $g.Dispose()
    $bitmap
}

function Get-FrameBytes([System.Drawing.Bitmap]$bitmap) {
    $size = $bitmap.Width
    $stream = New-Object System.IO.MemoryStream
    if ($size -ge 256) {
        $bitmap.Save($stream, [System.Drawing.Imaging.ImageFormat]::Png)
        return ,$stream.ToArray()
    }

    # Smaller sizes are stored uncompressed, which every reader of .ico files understands.
    $w = New-Object System.IO.BinaryWriter($stream)
    $w.Write([int]40); $w.Write([int]$size); $w.Write([int]($size * 2)); $w.Write([int16]1); $w.Write([int16]32)
    $w.Write([int]0); $w.Write([int]0); $w.Write([int]0); $w.Write([int]0); $w.Write([int]0); $w.Write([int]0)
    for ($y = $size - 1; $y -ge 0; $y--) {
        for ($x = 0; $x -lt $size; $x++) {
            $p = $bitmap.GetPixel($x, $y)
            $w.Write([byte]$p.B); $w.Write([byte]$p.G); $w.Write([byte]$p.R); $w.Write([byte]$p.A)
        }
    }
    $maskRow = [int]([Math]::Ceiling($size / 32.0) * 4)
    $w.Write((New-Object byte[] ($maskRow * $size)))
    $w.Flush()
    ,$stream.ToArray()
}

$sizes = 16, 20, 24, 32, 40, 48, 64, 256
$frames = foreach ($size in $sizes) { ,(Get-FrameBytes (New-Frame $size)) }
$target = Join-Path $PSScriptRoot '..\src\Blackglass.Clip\app.ico'
$out = New-Object System.IO.BinaryWriter([System.IO.File]::Create($target))
$out.Write([int16]0); $out.Write([int16]1); $out.Write([int16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $dimension = if ($sizes[$i] -ge 256) { 0 } else { $sizes[$i] }
    $out.Write([byte]$dimension); $out.Write([byte]$dimension); $out.Write([byte]0); $out.Write([byte]0)
    $out.Write([int16]1); $out.Write([int16]32); $out.Write([int]$frames[$i].Length); $out.Write([int]$offset)
    $offset += $frames[$i].Length
}
foreach ($frame in $frames) { $out.Write($frame) }
$out.Close()
"wrote $((Get-Item $target).Length) bytes to $((Resolve-Path $target).Path)"

if ($Preview) {
    # A sheet showing the large icon and the small sizes enlarged, on a mid grey.
    $sheet = New-Object System.Drawing.Bitmap(700, 300)
    $g = [System.Drawing.Graphics]::FromImage($sheet)
    $g.Clear([System.Drawing.Color]::FromArgb(255, 120, 124, 132))
    $g.DrawImage((New-Frame 256), 20, 22)
    $g.InterpolationMode = 'NearestNeighbor'
    $g.PixelOffsetMode = 'Half'
    $g.DrawImage((New-Frame 16), 300, 22, 128, 128)
    $g.DrawImage((New-Frame 24), 440, 22, 120, 120)
    $g.DrawImage((New-Frame 32), 572, 22, 96, 96)
    $g.DrawImage((New-Frame 16), 300, 200)
    $g.DrawImage((New-Frame 24), 330, 200)
    $g.DrawImage((New-Frame 32), 370, 200)
    $g.DrawImage((New-Frame 48), 420, 200)
    $g.Dispose()
    $sheet.Save($Preview, [System.Drawing.Imaging.ImageFormat]::Png)
    "wrote preview to $Preview"
}