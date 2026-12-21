param([string]$dir, [string]$outDir)
Add-Type -AssemblyName System.Drawing
$CW = 377; $CH = 457          # canvas comum (altura do livro-4, com chifres)
$colors = @(
    @("vermelho", 0.96, 0.10, 0.12),
    @("amarelo", 1.00, 0.92, 0.02),
    @("verde", 0.20, 0.80, 0.06),
    @("azul", 0.05, 0.48, 1.00),
    @("roxo", 0.64, 0.14, 0.96)
)
function Load([string]$p) {
    $tmp = [System.Drawing.Bitmap]::FromFile($p)
    $b = New-Object System.Drawing.Bitmap($tmp.Width, $tmp.Height, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($b); $g.DrawImage($tmp, 0, 0, $tmp.Width, $tmp.Height); $g.Dispose(); $tmp.Dispose()
    return $b
}
function GetBytes($bmp) {
    $rect = New-Object System.Drawing.Rectangle(0, 0, $bmp.Width, $bmp.Height)
    $d = $bmp.LockBits($rect, [System.Drawing.Imaging.ImageLockMode]::ReadOnly, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $bytes = New-Object byte[] ($d.Stride * $bmp.Height)
    [System.Runtime.InteropServices.Marshal]::Copy($d.Scan0, $bytes, 0, $bytes.Length)
    $bmp.UnlockBits($d)
    return $bytes
}
function SetBytes($bmp, [byte[]]$bytes) {
    $rect = New-Object System.Drawing.Rectangle(0, 0, $bmp.Width, $bmp.Height)
    $d = $bmp.LockBits($rect, [System.Drawing.Imaging.ImageLockMode]::WriteOnly, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    [System.Runtime.InteropServices.Marshal]::Copy($bytes, 0, $d.Scan0, $bytes.Length)
    $bmp.UnlockBits($d)
}
function Morph([byte[]]$m, [int]$w, [int]$h, [int]$r, [bool]$erode) {
    $t = [byte[]]::new($w * $h); $o = [byte[]]::new($w * $h)
    for ($y = 0; $y -lt $h; $y++) {
        $row = $y * $w
        for ($x = 0; $x -lt $w; $x++) {
            $v = $m[$row + $x]
            for ($k = -$r; $k -le $r; $k++) {
                $xx = $x + $k; if ($xx -lt 0 -or $xx -ge $w) { if ($erode) { $v = 0 }; continue }
                $s = $m[$row + $xx]
                if ($erode) { if ($s -eq 0) { $v = 0; break } } else { if ($s -eq 1) { $v = 1; break } }
            }
            $t[$row + $x] = $v
        }
    }
    for ($x = 0; $x -lt $w; $x++) {
        for ($y = 0; $y -lt $h; $y++) {
            $v = $t[$y * $w + $x]
            for ($k = -$r; $k -le $r; $k++) {
                $yy = $y + $k; if ($yy -lt 0 -or $yy -ge $h) { if ($erode) { $v = 0 }; continue }
                $s = $t[$yy * $w + $x]
                if ($erode) { if ($s -eq 0) { $v = 0; break } } else { if ($s -eq 1) { $v = 1; break } }
            }
            $o[$y * $w + $x] = $v
        }
    }
    return $o
}
# Mantem so os pedacos com area minima (tira fios e pontinhos soltos)
function KeepBig([byte[]]$m, [int]$w, [int]$h, [int]$minArea) {
    $seen = [byte[]]::new($w * $h); $o = [byte[]]::new($w * $h)
    $stack = New-Object System.Collections.Generic.Stack[int]
    $comp = New-Object System.Collections.Generic.List[int]
    for ($s = 0; $s -lt $w * $h; $s++) {
        if ($m[$s] -eq 0 -or $seen[$s] -eq 1) { continue }
        $comp.Clear(); $stack.Push($s); $seen[$s] = 1
        while ($stack.Count -gt 0) {
            $p = $stack.Pop(); $comp.Add($p)
            $x = $p % $w; $y = [math]::Floor($p / $w)
            if ($x -gt 0) { $q = $p - 1; if ($m[$q] -eq 1 -and $seen[$q] -eq 0) { $seen[$q] = 1; $stack.Push($q) } }
            if ($x -lt $w - 1) { $q = $p + 1; if ($m[$q] -eq 1 -and $seen[$q] -eq 0) { $seen[$q] = 1; $stack.Push($q) } }
            if ($y -gt 0) { $q = $p - $w; if ($m[$q] -eq 1 -and $seen[$q] -eq 0) { $seen[$q] = 1; $stack.Push($q) } }
            if ($y -lt $h - 1) { $q = $p + $w; if ($m[$q] -eq 1 -and $seen[$q] -eq 0) { $seen[$q] = 1; $stack.Push($q) } }
        }
        if ($comp.Count -ge $minArea) { foreach ($p in $comp) { $o[$p] = 1 } }
    }
    return $o
}
# Caixa do corpo do livro: linhas com pelo menos 250 px opacos (ignora chifres)
function BodyBox([byte[]]$src, [int]$w, [int]$h) {
    $minx = 9999; $maxx = 0; $miny = 9999; $maxy = 0
    for ($y = 0; $y -lt $h; $y++) {
        $cnt = 0; $rx0 = 9999; $rx1 = 0
        for ($x = 0; $x -lt $w; $x++) { if ($src[($y * $w + $x) * 4 + 3] -gt 128) { $cnt++; if ($x -lt $rx0) { $rx0 = $x }; if ($x -gt $rx1) { $rx1 = $x } } }
        if ($cnt -ge 250) { if ($y -lt $miny) { $miny = $y }; if ($y -gt $maxy) { $maxy = $y }; if ($rx0 -lt $minx) { $minx = $rx0 }; if ($rx1 -gt $maxx) { $maxx = $rx1 } }
    }
    return @($minx, $miny, $maxx, $maxy)
}
# Ouro: verde alto em relacao ao vermelho, pouco azul; fecha buracos pequenos (sombras dentro do ouro) e engorda 1 px
function GoldLayer($bmp, [bool]$brownCover) {
    $w = $bmp.Width; $h = $bmp.Height
    $src = GetBytes $bmp
    $box = BodyBox $src $w $h
    $pagesTop = $box[3] - 100
    $m = [byte[]]::new($w * $h)
    for ($p = 0; $p -lt $w * $h; $p++) {
        $i = $p * 4
        if ($src[$i + 3] -lt 30) { continue }
        if ([math]::Floor($p / $w) -gt $pagesTop) { continue }
        $r = $src[$i + 2] / 255.0; $g = $src[$i + 1] / 255.0; $b = $src[$i] / 255.0
        if ($r -lt 0.05) { continue }
        if ($b / $r -gt 0.45) { continue }
        # matiz: ouro 30-50 graus, couro laranja/marrom 20-27
        $mx = [math]::Max($r, [math]::Max($g, $b)); $mn = [math]::Min($r, [math]::Min($g, $b))
        $hue = 0.0; if ($mx -gt $mn) { $hue = 60.0 * ($g - $b) / ($mx - $mn) }
        $hmin = 28.5; if ($brownCover) { $hmin = 27.5 }
        if ($hue -ge $hmin -or ($brownCover -and $r -ge 0.76)) { $m[$p] = 1 }
    }
    $m = Morph $m $w $h 4 $false
    $m = Morph $m $w $h 4 $true
    $m = Morph $m $w $h 3 $true      # abertura: some com os fios finos de brilho da borda da capa
    $m = Morph $m $w $h 3 $false
    $m = KeepBig $m $w $h 1500
    $m = Morph $m $w $h 1 $false
    $dst = [byte[]]::new($src.Length)
    for ($p = 0; $p -lt $w * $h; $p++) {
        if ($m[$p] -eq 0) { continue }
        $i = $p * 4
        $dst[$i] = $src[$i]; $dst[$i + 1] = $src[$i + 1]; $dst[$i + 2] = $src[$i + 2]; $dst[$i + 3] = $src[$i + 3]
    }
    $o = New-Object System.Drawing.Bitmap($w, $h, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    SetBytes $o $dst
    return @($o, $box)
}
# Base tingida: tudo que e couro (pouco azul) recebe a cor, preservando a luminancia
function TintBase($bmp, [double]$cr, [double]$cg, [double]$cb) {
    $src = GetBytes $bmp
    $dst = [byte[]]::new($src.Length)
    [array]::Copy($src, $dst, $src.Length)
    $lref = 0.40
    for ($i = 0; $i -lt $src.Length; $i += 4) {
        if ($src[$i + 3] -eq 0) { continue }
        $b = $src[$i] / 255.0; $g = $src[$i + 1] / 255.0; $r = $src[$i + 2] / 255.0
        if ($r -lt 0.02 -or $b / $r -gt 0.42) { continue }
        $l = (0.299 * $r + 0.587 * $g + 0.114 * $b) / $lref
        if ($l -le 1) { $tr = $cr * $l; $tg = $cg * $l; $tb = $cb * $l }
        else { $k = [math]::Min(1.0, ($l - 1) * 0.55); $tr = $cr + (1 - $cr) * $k; $tg = $cg + (1 - $cg) * $k; $tb = $cb + (1 - $cb) * $k }
        $dst[$i] = [byte][math]::Round([math]::Min(1.0, $tb) * 255)
        $dst[$i + 1] = [byte][math]::Round([math]::Min(1.0, $tg) * 255)
        $dst[$i + 2] = [byte][math]::Round([math]::Min(1.0, $tr) * 255)
    }
    $o = New-Object System.Drawing.Bitmap($bmp.Width, $bmp.Height, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    SetBytes $o $dst
    return $o
}
function Canvas() { return New-Object System.Drawing.Bitmap($CW, $CH, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb) }

$base = Load (Join-Path $dir "livro-1.png")
$baseBox = BodyBox (GetBytes $base) $base.Width $base.Height
$baseOff = @(0, ($CH - $base.Height))      # livro-1 encostado embaixo do canvas
"base box $($baseBox -join ',') offset $($baseOff -join ',')"
$bx = $baseBox[0] + $baseOff[0]; $by = $baseBox[1] + $baseOff[1]; $bw = $baseBox[2] - $baseBox[0]; $bh = $baseBox[3] - $baseBox[1]

# Camadas de ornamento, ja no espaco do canvas (corpo do livro de origem esticado para o corpo do livro-1)
$ornaments = @{}
foreach ($src in @("livro-2.png", "livro-3.png", "livro-4-sem-marcador.png")) {
    $bmp = Load (Join-Path $dir $src)
    $res = GoldLayer $bmp ($src -ne "livro-2.png")
    $gold = $res[0]; $box = $res[1]
    "$src box $($box -join ',')"
    $sx = $bw / [double]($box[2] - $box[0]); $sy = $bh / [double]($box[3] - $box[1])
    $c = Canvas
    $g = [System.Drawing.Graphics]::FromImage($c)
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $dx = $bx - $box[0] * $sx; $dy = $by - $box[1] * $sy
    $g.DrawImage($gold, [single]$dx, [single]$dy, [single]($gold.Width * $sx), [single]($gold.Height * $sy))
    $g.Dispose()
    $name = "ornamento-" + $src.Replace("livro-", "").Replace("-sem-marcador", "").Replace(".png", "") + ".png"
    $c.Save((Join-Path $outDir $name))
    $ornaments[$src] = $c
    $gold.Dispose(); $bmp.Dispose()
}

# Folha: linhas = etapa 1..4, colunas = original laranja + 5 cores
$states = @(@("livro-1.png", $null), @("livro-2.png", "livro-2.png"), @("livro-3.png", "livro-3.png"), @("livro-4-sem-marcador.png", "livro-4-sem-marcador.png"))
$cell = 190; $pad = 10
$sheet = New-Object System.Drawing.Bitmap(($pad + ($cell + $pad) * 6), ($pad + ($cell + $pad) * 4))
$sg = [System.Drawing.Graphics]::FromImage($sheet)
$sg.Clear([System.Drawing.Color]::FromArgb(255, 236, 222, 200))
$sg.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
$scale = [math]::Min($cell / $CW, $cell / $CH); $dw = [int]($CW * $scale); $dh = [int]($CH * $scale)
$tinted = @{}
foreach ($col in $colors) { $tinted[$col[0]] = TintBase $base $col[1] $col[2] $col[3] }
$row = 0
foreach ($st in $states) {
    $y = $pad + $row * ($cell + $pad)
    $orig = Load (Join-Path $dir $st[0])
    $c = Canvas; $g = [System.Drawing.Graphics]::FromImage($c); $g.DrawImage($orig, 0, $CH - $orig.Height, $orig.Width, $orig.Height); $g.Dispose()
    $sg.DrawImage($c, $pad + ($cell - $dw) / 2, $y + ($cell - $dh) / 2, $dw, $dh); $c.Dispose(); $orig.Dispose()
    $ci = 1
    foreach ($col in $colors) {
        $c = Canvas; $g = [System.Drawing.Graphics]::FromImage($c)
        $g.DrawImage($tinted[$col[0]], $baseOff[0], $baseOff[1], $base.Width, $base.Height)
        if ($st[1]) { $g.DrawImage($ornaments[$st[1]], 0, 0, $CW, $CH) }
        $g.Dispose()
        $c.Save((Join-Path $outDir ("livro-etapa" + ($row + 1) + "-" + $col[0] + ".png")))
        $sg.DrawImage($c, $pad + $ci * ($cell + $pad) + ($cell - $dw) / 2, $y + ($cell - $dh) / 2, $dw, $dh)
        $c.Dispose(); $ci++
    }
    $row++
}
$sg.Dispose()
$sheet.Save((Join-Path $outDir "livros-camadas.png"), [System.Drawing.Imaging.ImageFormat]::Png)
"saved"
