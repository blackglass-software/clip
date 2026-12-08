# make-installer-art.ps1
<#
.SYNOPSIS
Draws the two pictures the installer's screens use and writes them to the installer folder.

.DESCRIPTION
banner.bmp is the strip across the top of the progress screen: white, with the app icon at the right.
dialog.bmp is the background of the finish screen: dark glass down the left with the app icon on it,
white under the text. Both are made from src\Blackglass.Clip\app.ico, so run make-icon.ps1 first if
the icon has changed.
#>
Add-Type -AssemblyName System.Drawing
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$icon = (New-Object System.Drawing.Icon("$root\src\Blackglass.Clip\app.ico", 256, 256)).ToBitmap()

function Save-Art([int]$width, [int]$height, [scriptblock]$draw, [string]$name) {
    $bitmap = New-Object System.Drawing.Bitmap($width, $height, [System.Drawing.Imaging.PixelFormat]::Format24bppRgb)
    $g = [System.Drawing.Graphics]::FromImage($bitmap)
    $g.SmoothingMode = 'AntiAlias'
    $g.InterpolationMode = 'HighQualityBicubic'
    $g.PixelOffsetMode = 'HighQuality'
    $g.Clear([System.Drawing.Color]::White)
    & $draw $g
    $g.Dispose()
    $target = "$root\installer\$name"
    $bitmap.Save($target, [System.Drawing.Imaging.ImageFormat]::Bmp)
    $bitmap.Dispose()
    "wrote $name, $width x $height"
}

Save-Art 493 58 {
    param($g)
    $g.DrawImage($icon, 441, 7, 44, 44)
} 'banner.bmp'

Save-Art 493 312 {
    param($g)
    # The glass, in the tones of the icon's tile, with its pale edge down the right-hand side.
    $strip = New-Object System.Drawing.Rectangle(0, 0, 164, 312)
    $glass = New-Object System.Drawing.Drawing2D.LinearGradientBrush($strip, [System.Drawing.Color]::FromArgb(58, 61, 70), [System.Drawing.Color]::FromArgb(16, 17, 20), 90.0)
    $g.FillRectangle($glass, $strip)
    $edge = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(86, 90, 102), 1)
    $g.DrawLine($edge, 163, 0, 163, 312)
    $g.DrawImage($icon, 34, 40, 96, 96)
} 'dialog.bmp'