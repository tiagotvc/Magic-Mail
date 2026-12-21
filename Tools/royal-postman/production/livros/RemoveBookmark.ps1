param([string]$src, [string]$out, [int]$margin = 14)
Add-Type -AssemblyName System.Drawing
$bmp = [System.Drawing.Bitmap]::FromFile($src)
$res = New-Object System.Drawing.Bitmap($bmp.Width, $bmp.Height, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$gfx = [System.Drawing.Graphics]::FromImage($res)
$gfx.DrawImage($bmp, 0, 0, $bmp.Width, $bmp.Height)
$gfx.Dispose()
function Clamp([double]$v) { return [int][math]::Max(0, [math]::Min(255, [math]::Round($v))) }
$log = @()
for ($y = 320; $y -lt $bmp.Height; $y++) {
    $x0 = -1; $x1 = -1
    for ($x = 150; $x -lt 310; $x++) {
        $c = $bmp.GetPixel($x, $y)
        if ($c.A -gt 30 -and $c.R -gt 140 -and $c.G -lt 135 -and $c.B -lt 135 -and [math]::Abs($c.G - $c.B) -le 22 -and ($c.R - $c.G) -gt 80) {
            if ($x0 -lt 0) { $x0 = $x }
            $x1 = $x
        }
    }
    if ($x0 -lt 0) { continue }
    $xa = $x0 - $margin; $xz = $x1 + $margin
    $l = @(0.0, 0.0, 0.0, 0.0); $r = @(0.0, 0.0, 0.0, 0.0)
    for ($k = 0; $k -lt 3; $k++) {
        $c = $bmp.GetPixel($xa - 1 - $k, $y); $l[0] += $c.A; $l[1] += $c.R; $l[2] += $c.G; $l[3] += $c.B
        $c = $bmp.GetPixel($xz + 1 + $k, $y); $r[0] += $c.A; $r[1] += $c.R; $r[2] += $c.G; $r[3] += $c.B
    }
    for ($i = 0; $i -lt 4; $i++) { $l[$i] /= 3.0; $r[$i] /= 3.0 }
    for ($x = $xa; $x -le $xz; $x++) {
        $t = ($x - $xa) / [double]($xz - $xa)
        $va = Clamp ($l[0] + ($r[0] - $l[0]) * $t)
        $vr = Clamp ($l[1] + ($r[1] - $l[1]) * $t)
        $vg = Clamp ($l[2] + ($r[2] - $l[2]) * $t)
        $vb = Clamp ($l[3] + ($r[3] - $l[3]) * $t)
        if ($va -lt 8) { $va = 0; $vr = 0; $vg = 0; $vb = 0 }
        $res.SetPixel($x, $y, [System.Drawing.Color]::FromArgb($va, $vr, $vg, $vb))
    }
    if ($y % 20 -eq 0) { $log += "y=$y run $x0-$x1" }
}
$log -join "; "
$res.Save($out, [System.Drawing.Imaging.ImageFormat]::Png)
$res.Dispose(); $bmp.Dispose()
"saved $out"
