Add-Type -AssemblyName System.Drawing

function New-ClapperBitmap([int]$S) {
    $bmp = New-Object System.Drawing.Bitmap($S, $S, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.Clear([System.Drawing.Color]::Transparent)

    $slate = [System.Drawing.Color]::FromArgb(255, 43, 54, 66)
    $slateLt = [System.Drawing.Color]::FromArgb(255, 60, 74, 90)
    $white = [System.Drawing.Color]::FromArgb(255, 245, 247, 250)
    $black = [System.Drawing.Color]::FromArgb(255, 28, 33, 40)
    $line = [System.Drawing.Color]::FromArgb(255, 120, 134, 150)

    # ---- Board body (lower part) ----
    $bx = 0.08 * $S; $by = 0.40 * $S; $bw = 0.84 * $S; $bh = 0.50 * $S
    $radius = 0.06 * $S
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = 2 * $radius
    $path.AddArc($bx, $by, $d, $d, 180, 90)
    $path.AddArc($bx + $bw - $d, $by, $d, $d, 270, 90)
    $path.AddArc($bx + $bw - $d, $by + $bh - $d, $d, $d, 0, 90)
    $path.AddArc($bx, $by + $bh - $d, $d, $d, 90, 90)
    $path.CloseFigure()
    $brush = New-Object System.Drawing.SolidBrush($slate)
    $g.FillPath($brush, $path)
    $brush.Dispose()

    # subtle "writing" lines on the board
    $pen = New-Object System.Drawing.Pen($line, [Math]::Max(1, $S * 0.012))
    for ($i = 0; $i -lt 3; $i++) {
        $ly = $by + 0.14 * $S + $i * 0.11 * $S
        $g.DrawLine($pen, $bx + 0.08 * $S, $ly, $bx + $bw - 0.45 * $S, $ly)
    }
    $pen.Dispose()
    $path.Dispose()

    # ---- Clapper stick (top), rotated open ----
    $state = $g.Save()
    $hingeX = 0.12 * $S
    $hingeY = 0.40 * $S
    $g.TranslateTransform($hingeX, $hingeY)
    $g.RotateTransform(-10)

    $barW = 0.80 * $S
    $barH = 0.17 * $S
    $barRect = New-Object System.Drawing.RectangleF(0, (-$barH), $barW, $barH)

    $wb = New-Object System.Drawing.SolidBrush($white)
    $g.FillRectangle($wb, $barRect)
    $wb.Dispose()

    # diagonal black stripes, clipped to the bar
    $g.SetClip($barRect)
    $bb = New-Object System.Drawing.SolidBrush($black)
    $stripeW = 0.13 * $S
    $slant = $barH * 1.2
    $x = - $slant
    while ($x -lt $barW + $slant) {
        $pts = @(
            (New-Object System.Drawing.PointF($x, 0)),
            (New-Object System.Drawing.PointF(($x + $stripeW), 0)),
            (New-Object System.Drawing.PointF(($x + $stripeW + $slant), (-$barH))),
            (New-Object System.Drawing.PointF(($x + $slant), (-$barH)))
        )
        $g.FillPolygon($bb, $pts)
        $x += 2 * $stripeW
    }
    $bb.Dispose()
    $g.ResetClip()

    # thin outline around the stick
    $pen2 = New-Object System.Drawing.Pen($slateLt, [Math]::Max(1, $S * 0.01))
    $g.DrawRectangle($pen2, 0, (-$barH), $barW, $barH)
    $pen2.Dispose()

    $g.Restore($state)

    # hinge pin
    $hb = New-Object System.Drawing.SolidBrush($slateLt)
    $r = 0.035 * $S
    $g.FillEllipse($hb, $hingeX - $r, $hingeY - $r, 2 * $r, 2 * $r)
    $hb.Dispose()

    $g.Dispose()
    return $bmp
}

$sizes = @(16, 20, 24, 32, 40, 48, 64, 128, 256)
$pngs = @()
foreach ($s in $sizes) {
    $bmp = New-ClapperBitmap $s
    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $pngs += , ($ms.ToArray())
    $bmp.Dispose()
    $ms.Dispose()
}

$out = "M:\Dev\git\MKVtoM4vBatchConvert\src\MKVtoM4vBatchConvert\appicon.ico"
$fs = [System.IO.File]::Create($out)
$bw = New-Object System.IO.BinaryWriter($fs)
$bw.Write([UInt16]0)            # reserved
$bw.Write([UInt16]1)            # type = icon
$bw.Write([UInt16]$sizes.Count) # count

$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $s = $sizes[$i]
    $len = $pngs[$i].Length
    $bw.Write([Byte]($s -band 0xFF))   # width (0 = 256)
    $bw.Write([Byte]($s -band 0xFF))   # height
    $bw.Write([Byte]0)                 # color count
    $bw.Write([Byte]0)                 # reserved
    $bw.Write([UInt16]1)               # planes
    $bw.Write([UInt16]32)              # bit count
    $bw.Write([UInt32]$len)            # bytes in resource
    $bw.Write([UInt32]$offset)         # offset
    $offset += $len
}
foreach ($p in $pngs) { $bw.Write($p) }
$bw.Flush(); $bw.Close(); $fs.Close()
Write-Host "Wrote $out ($((Get-Item $out).Length) bytes)"
