# Monta os atlas de emblemas de equipe (borda + miolo + símbolo recolorido) a partir da arte da pasta "Modais".
# Saída: Assets/Royal Postman Art/Resources/Emblems/emblems-solar.png (borda dourada) e emblems-lunar.png (borda prateada).
# Ordem dos emblemas (tem que bater com EmblemCatalog.cs): índice = símbolo * 4 + cor.
#   símbolos: 0 raio, 1 fantasma, 2 sol, 3 lua, 4 losango, 5 espadas, 6 machados, 7 pistolas, 8 caveira, 9 pergaminho, 10 poção
#   cores do símbolo: 0 amarelo, 1 rosa, 2 azul, 3 vermelho
# Uso: powershell -File Tools/emblems/BuildEmblemAtlas.ps1 [-Source "<pasta Modais>"]
param(
    [string]$Source = "C:\Users\Tiago Carvalho\Desktop\Teams screen new\Modais",
    [string]$Project = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
)
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @"
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

public static class EmblemGen
{
    public const int W = 492, H = 490;            // emblema montado: o escudo foi afinado a 88% da largura da borda original (559)
    public const float Squeeze = 0.88f;
    public const int FillX = 32, FillY = 41;      // onde o miolo (494x407) entra na borda
    public const float CenterX = 246f, CenterY = 232f, BoxW = 215f, BoxH = 205f;   // caixa do símbolo: menor e um pouco mais alta, onde o escudo é mais largo

    static int[] Read(Bitmap b)
    {
        var d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        var a = new int[b.Width * b.Height];
        Marshal.Copy(d.Scan0, a, 0, a.Length);
        b.UnlockBits(d);
        return a;
    }

    static Bitmap Make(int[] a, int w, int h)
    {
        var b = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        var d = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        Marshal.Copy(a, 0, d.Scan0, a.Length);
        b.UnlockBits(d);
        return b;
    }

    /// Recorta a célula, apaga os respingos soltos (componentes pequenos) e corta rente ao desenho.
    public static Bitmap CleanCrop(Bitmap src, Rectangle cell)
    {
        var px = Read(src);
        int w = cell.Width, h = cell.Height;
        var a = new int[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                a[y * w + x] = px[(cell.Y + y) * src.Width + cell.X + x];

        var label = new int[w * h];
        var areas = new List<int>();
        var stack = new Stack<int>();
        for (int i = 0; i < a.Length; i++)
        {
            if (label[i] != 0 || ((a[i] >> 24) & 255) < 128) continue;
            int id = areas.Count + 1, area = 0;
            label[i] = id; stack.Push(i);
            while (stack.Count > 0)
            {
                int p = stack.Pop(); area++;
                int x = p % w, y = p / w;
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = x + dx, ny = y + dy;
                        if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                        int q = ny * w + nx;
                        if (label[q] != 0 || ((a[q] >> 24) & 255) < 128) continue;
                        label[q] = id; stack.Push(q);
                    }
            }
            areas.Add(area);
        }
        int max = 0; foreach (var v in areas) if (v > max) max = v;
        var keep = new bool[areas.Count + 1];
        for (int i = 0; i < areas.Count; i++) keep[i + 1] = areas[i] >= max * 0.03;

        var near = new bool[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                if (label[y * w + x] != 0 && keep[label[y * w + x]])
                    for (int dy = -3; dy <= 3; dy++)
                        for (int dx = -3; dx <= 3; dx++)
                        {
                            int nx = x + dx, ny = y + dy;
                            if (nx >= 0 && ny >= 0 && nx < w && ny < h) near[ny * w + nx] = true;
                        }
        int minx = w, miny = h, maxx = -1, maxy = -1;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                if (!near[i]) { a[i] = 0; continue; }
                if (((a[i] >> 24) & 255) < 8) continue;
                if (x < minx) minx = x; if (x > maxx) maxx = x; if (y < miny) miny = y; if (y > maxy) maxy = y;
            }
        int cw = maxx - minx + 1, ch = maxy - miny + 1;
        var o = new int[cw * ch];
        for (int y = 0; y < ch; y++)
            for (int x = 0; x < cw; x++)
                o[y * cw + x] = a[(miny + y) * w + minx + x];
        return Make(o, cw, ch);
    }

    static void ToHsv(int r, int g, int b, out float hue, out float sat, out float val)
    {
        float rf = r / 255f, gf = g / 255f, bf = b / 255f;
        float mx = Math.Max(rf, Math.Max(gf, bf)), mn = Math.Min(rf, Math.Min(gf, bf)), d = mx - mn;
        val = mx; sat = mx <= 0f ? 0f : d / mx;
        if (d <= 0f) { hue = 0f; return; }
        if (mx == rf) hue = 60f * (((gf - bf) / d) % 6f);
        else if (mx == gf) hue = 60f * (((bf - rf) / d) + 2f);
        else hue = 60f * (((rf - gf) / d) + 4f);
        if (hue < 0f) hue += 360f;
    }

    static void FromHsv(float hue, float sat, float val, out int r, out int g, out int b)
    {
        hue = ((hue % 360f) + 360f) % 360f;
        float c = val * sat, x = c * (1f - Math.Abs((hue / 60f) % 2f - 1f)), m = val - c;
        float rf, gf, bf;
        if (hue < 60f) { rf = c; gf = x; bf = 0; }
        else if (hue < 120f) { rf = x; gf = c; bf = 0; }
        else if (hue < 180f) { rf = 0; gf = c; bf = x; }
        else if (hue < 240f) { rf = 0; gf = x; bf = c; }
        else if (hue < 300f) { rf = x; gf = 0; bf = c; }
        else { rf = c; gf = 0; bf = x; }
        r = (int)Math.Round((rf + m) * 255f); g = (int)Math.Round((gf + m) * 255f); b = (int)Math.Round((bf + m) * 255f);
    }

    /// Troca o tom do símbolo para targetHue mantendo luz e sombra: o dourado vira rosa, azul ou vermelho com o mesmo relevo.
    public static Bitmap Recolor(Bitmap src, float targetHue, float satBoost)
    {
        var a = Read(src);
        double sx = 0, sy = 0;
        for (int i = 0; i < a.Length; i++)
        {
            int al = (a[i] >> 24) & 255; if (al < 200) continue;
            float h, s, v; ToHsv((a[i] >> 16) & 255, (a[i] >> 8) & 255, a[i] & 255, out h, out s, out v);
            if (s < 0.25f) continue;
            sx += Math.Cos(h * Math.PI / 180.0) * s; sy += Math.Sin(h * Math.PI / 180.0) * s;
        }
        float baseHue = (float)(Math.Atan2(sy, sx) * 180.0 / Math.PI);
        float shift = targetHue - baseHue;
        for (int i = 0; i < a.Length; i++)
        {
            int al = (a[i] >> 24) & 255; if (al == 0) continue;
            float h, s, v; ToHsv((a[i] >> 16) & 255, (a[i] >> 8) & 255, a[i] & 255, out h, out s, out v);
            int r, g, b; FromHsv(h + shift, Math.Min(1f, s * satBoost), v, out r, out g, out b);
            a[i] = (al << 24) | (r << 16) | (g << 8) | b;
        }
        return Make(a, src.Width, src.Height);
    }

    static Bitmap Tinted(Bitmap src, float alpha)
    {
        var o = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(o))
        {
            var m = new ColorMatrix(new float[][] {
                new float[] {0, 0, 0, 0, 0}, new float[] {0, 0, 0, 0, 0}, new float[] {0, 0, 0, 0, 0},
                new float[] {0, 0, 0, alpha, 0}, new float[] {0.1f, 0.0f, 0.2f, 0, 1} });
            var at = new ImageAttributes(); at.SetColorMatrix(m);
            g.DrawImage(src, new Rectangle(0, 0, src.Width, src.Height), 0, 0, src.Width, src.Height, GraphicsUnit.Pixel, at);
        }
        return o;
    }

    static void Mass(Bitmap s, out float cx, out float cy)
    {
        var a = Read(s); int w = s.Width, h = s.Height;
        double sx = 0, sy = 0, n = 0; int x0 = w, x1 = -1, y0 = h, y1 = -1;
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
        {
            int al = (a[y * w + x] >> 24) & 255; if (al < 40) continue;
            sx += x; sy += y; n++;
            if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y;
        }
        if (n == 0) { cx = w / 2f; cy = h / 2f; return; }
        cx = (float)(sx / n + (x0 + x1) / 2.0) / 2f; cy = (float)(sy / n + (y0 + y1) / 2.0) / 2f;
    }

    /// Borda + miolo + símbolo (com sombra suave), em 559x490.
    public static Bitmap Compose(Bitmap border, Bitmap fill, Bitmap symbol)
    {
        var o = new Bitmap(W, H, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(o))
        {
            g.Clear(Color.Transparent);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.SmoothingMode = SmoothingMode.HighQuality;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.DrawImage(border, 0, 0, W, H);
            g.DrawImage(fill, FillX * Squeeze, FillY, fill.Width * Squeeze, fill.Height);

            float k = Math.Min(BoxW / symbol.Width, BoxH / symbol.Height);
            float w = symbol.Width * k, h = symbol.Height * k;
            float ox, oy; Mass(symbol, out ox, out oy);   // centro visual do desenho (média entre a caixa e o peso dos pixels)
            float x = CenterX - ox * k, y = CenterY - oy * k;
            using (var shade = Tinted(symbol, 0.16f))
            {
                float[][] offs = { new float[] {0, 5}, new float[] {3, 6}, new float[] {-3, 6}, new float[] {0, 9}, new float[] {0, 3} };
                foreach (var f in offs) g.DrawImage(shade, x + f[0], y + f[1], w, h);
            }
            g.DrawImage(symbol, x, y, w, h);
        }
        return o;
    }

    public static Bitmap Open(string path)
    {
        using (var tmp = new Bitmap(path))
        {
            var o = new Bitmap(tmp.Width, tmp.Height, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(o)) g.DrawImage(tmp, 0, 0, tmp.Width, tmp.Height);
            return o;
        }
    }

    public static void Paste(Bitmap atlas, Bitmap emblem, int x, int y, int cw, int ch)
    {
        using (var g = Graphics.FromImage(atlas))
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.SmoothingMode = SmoothingMode.HighQuality;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.DrawImage(emblem, new Rectangle(x, y, cw, ch), 0, 0, emblem.Width, emblem.Height, GraphicsUnit.Pixel);
        }
    }
}
"@

$out = Join-Path $Project "Assets\Royal Postman Art\Resources\Emblems"
New-Item -ItemType Directory -Force $out | Out-Null

# --- símbolos (base dourada) ---
$sheet = [EmblemGen]::Open((Join-Path $Source "Oito emblemas mágicos reais.png"))
$cw = [int][math]::Floor($sheet.Width / 4); $ch = [int][math]::Floor($sheet.Height / 2)
function Cell($i) { [EmblemGen]::CleanCrop($sheet, (New-Object System.Drawing.Rectangle (($i % 4) * $cw), ([math]::Floor($i / 4) * $ch), $cw, $ch)) }
function Whole($file) { $b = [EmblemGen]::Open((Join-Path $Source $file)); [EmblemGen]::CleanCrop($b, (New-Object System.Drawing.Rectangle 0, 0, $b.Width, $b.Height)) }
$symbols = @(
    (Whole "Emblema dourado de raio (1).png"),          # 0 raio
    (Whole "Emblema de fantasma dourado (1).png"),      # 1 fantasma
    (Whole "Sol amarelo com raios separados.png"),      # 2 sol
    (Cell 0),                                           # 3 lua
    (Cell 1),                                           # 4 losango
    (Cell 2),                                           # 5 espadas
    (Cell 3),                                           # 6 machados
    (Cell 4),                                           # 7 pistolas
    (Cell 5),                                           # 8 caveira
    (Cell 6),                                           # 9 pergaminho
    (Cell 7)                                            # 10 poção
)
# --- cores do símbolo: tom alvo e reforço de saturação (amarelo, rosa, azul, vermelho) ---
$hues = @(46.0, 322.0, 205.0, 355.0)
$sats = @(1.0, 1.0, 1.0, 1.0)
$colored = @()
foreach ($s in $symbols) { $row = @(); for ($c = 0; $c -lt 4; $c++) { $row += , [EmblemGen]::Recolor($s, $hues[$c], $sats[$c]) }; $colored += , $row }

# --- miolos ---
$fills = @{
    amarelo = [EmblemGen]::Open((Join-Path $Source "miolo amarelo brasão.png"))
    azul    = [EmblemGen]::Open((Join-Path $Source "miolo aul brasão.png"))
    roxo    = [EmblemGen]::Open((Join-Path $Source "miolo roxo dark brasao.png"))
    verde   = [EmblemGen]::Open((Join-Path $Source "miolo verde brasão.png"))
}
# Duas opções de miolo por cor de símbolo, alternando de símbolo em símbolo (contraste bom, sem exagero).
$fillFor = @(
    @("roxo", "azul"),       # símbolo amarelo
    @("roxo", "verde"),      # rosa
    @("amarelo", "roxo"),    # azul
    @("amarelo", "azul")     # vermelho
)

$borders = @{
    solar = [EmblemGen]::Open((Join-Path $Source "borda dourada brasao.png"))
    lunar = [EmblemGen]::Open((Join-Path $Source "borda prateada brasao.png"))
}

$cellW = 197; $cellH = 196; $cols = 8; $rows = 6
foreach ($league in "solar", "lunar") {
    $atlas = New-Object System.Drawing.Bitmap ($cols * $cellW), ($rows * $cellH), ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    for ($s = 0; $s -lt $symbols.Count; $s++) {
        for ($c = 0; $c -lt 4; $c++) {
            $index = $s * 4 + $c
            $fill = $fills[$fillFor[$c][$s % 2]]
            $emblem = [EmblemGen]::Compose($borders[$league], $fill, $colored[$s][$c])
            [EmblemGen]::Paste($atlas, $emblem, ($index % $cols) * $cellW, [math]::Floor($index / $cols) * $cellH, $cellW, $cellH)
            $emblem.Dispose()
        }
    }
    $path = Join-Path $out "emblems-$league.png"
    $atlas.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $atlas.Dispose()
    Write-Host "ok $path"
}
