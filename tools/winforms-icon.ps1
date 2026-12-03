# Rysuje ikonę aplikacji Windows Forms (src/BlokLab.WinForms/app.ico) z logo strony
# (src/BlokLab.Web/wwwroot/favicon.svg): niebieski kwadrat z zaokrąglonymi rogami, blok i strzałka.
# Tylko Windows (System.Drawing). Uruchom z katalogu repozytorium:  powershell -File tools/winforms-icon.ps1
# Gdy zmieniasz logo na stronie, zmień też ten skrypt i wygeneruj ikonę ponownie.

Add-Type -AssemblyName System.Drawing

$accent = [System.Drawing.ColorTranslator]::FromHtml('#1f5fae')
$sizes = 16, 24, 32, 48, 64, 256

function New-RoundedRectangle([single]$x, [single]$y, [single]$w, [single]$h, [single]$r) {
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = 2 * $r
    $path.AddArc($x, $y, $d, $d, 180, 90)
    $path.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $path.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $path.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $path.CloseFigure()
    return $path
}

function New-LogoPng([int]$size) {
    $bitmap = New-Object System.Drawing.Bitmap $size, $size
    $g = [System.Drawing.Graphics]::FromImage($bitmap)
    $g.SmoothingMode = 'AntiAlias'
    $g.PixelOffsetMode = 'HighQuality'
    # Współrzędne z favicon.svg (viewBox 0 0 32 32).
    $g.ScaleTransform($size / 32.0, $size / 32.0)

    $background = New-RoundedRectangle 0 0 32 32 6
    $g.FillPath((New-Object System.Drawing.SolidBrush $accent), $background)

    $pen = New-Object System.Drawing.Pen ([System.Drawing.Color]::White), 2.5
    $pen.StartCap = 'Round'; $pen.EndCap = 'Round'; $pen.LineJoin = 'Round'
    $g.DrawLine($pen, 4, 16, 9, 16)
    $g.DrawLine($pen, 23, 16, 28, 16)
    $g.DrawLines($pen, [System.Drawing.PointF[]]@(
        (New-Object System.Drawing.PointF 25, 13),
        (New-Object System.Drawing.PointF 28, 16),
        (New-Object System.Drawing.PointF 25, 19)))
    $g.DrawPath($pen, (New-RoundedRectangle 9 10 14 12 1.5))
    $g.Dispose()

    $stream = New-Object System.IO.MemoryStream
    $bitmap.Save($stream, [System.Drawing.Imaging.ImageFormat]::Png)
    $bitmap.Dispose()
    return , $stream.ToArray()
}

# Plik ICO z obrazami PNG (Windows Vista i nowsze).
$images = @($sizes | ForEach-Object { , (New-LogoPng $_) })
$out = New-Object System.IO.MemoryStream
$w = New-Object System.IO.BinaryWriter $out
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $s = $sizes[$i]
    $dim = if ($s -ge 256) { 0 } else { $s }
    $w.Write([byte]$dim); $w.Write([byte]$dim); $w.Write([byte]0); $w.Write([byte]0)
    $w.Write([uint16]1); $w.Write([uint16]32)
    $w.Write([uint32]$images[$i].Length); $w.Write([uint32]$offset)
    $offset += $images[$i].Length
}
foreach ($png in $images) { $w.Write($png) }
$w.Flush()

$target = Join-Path (Get-Location) 'src/BlokLab.WinForms/app.ico'
New-Item -ItemType Directory -Force (Split-Path $target) | Out-Null
[System.IO.File]::WriteAllBytes($target, $out.ToArray())
Write-Output "Zapisano $target ($($out.Length) B, rozmiary: $($sizes -join ', '))"
