param(
    [Parameter(Mandatory = $true)]
    [string]$InputImage
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

if (-not (Test-Path $InputImage)) {
    throw "Input image not found: $InputImage"
}

$dir = Split-Path -Parent $MyInvocation.MyCommand.Path
$icoPath = Join-Path $dir 'app.ico'
$previewPath = Join-Path $dir 'app_icon_preview.png'

$srcImg = [System.Drawing.Image]::FromFile((Resolve-Path $InputImage).Path)
$cropSize = [Math]::Min($srcImg.Width, $srcImg.Height)
$cropX = [int](($srcImg.Width - $cropSize) / 2)
$cropY = [int](($srcImg.Height - $cropSize) / 2)
$srcRect = New-Object System.Drawing.Rectangle($cropX, $cropY, $cropSize, $cropSize)

function New-RoundedRectPath {
    param([float]$x, [float]$y, [float]$w, [float]$h, [float]$r)
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = $r * 2.0
    if ($d -gt $w) { $d = $w }
    if ($d -gt $h) { $d = $h }
    $path.AddArc($x, $y, $d, $d, 180, 90)
    $path.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $path.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $path.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $path.CloseFigure()
    return $path
}

function Render-IconFrame {
    param([int]$size)
    $bmp = New-Object System.Drawing.Bitmap($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
    $g.Clear([System.Drawing.Color]::Transparent)

    $margin = if ($size -ge 64) { [float]($size * 0.03) } else { 0.0 }
    $inner = [float]$size - ($margin * 2.0)
    $radius = [float]($inner * 0.22)

    $clipPath = New-RoundedRectPath -x $margin -y $margin -w $inner -h $inner -r $radius
    $state = $g.Save()
    $g.SetClip($clipPath)
    $destRect = New-Object System.Drawing.RectangleF($margin, $margin, $inner, $inner)
    $g.DrawImage($srcImg, $destRect, [System.Drawing.RectangleF]$srcRect, [System.Drawing.GraphicsUnit]::Pixel)
    $g.Restore($state)

    # Subtle frosted-glass rim so icon stands out crisply against both black and light wallpapers.
    $penW = [Math]::Max(1.0, [float]($size * 0.012))
    $rimInset = $margin + ($penW * 0.5)
    $rimSize = $inner - $penW
    $rimRadius = [Math]::Max(1.0, $radius - ($penW * 0.5))
    $rimPath = New-RoundedRectPath -x $rimInset -y $rimInset -w $rimSize -h $rimSize -r $rimRadius
    $rimPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(72, 186, 230, 253), $penW)
    $g.DrawPath($rimPen, $rimPath)

    $rimPen.Dispose()
    $rimPath.Dispose()
    $clipPath.Dispose()
    $g.Dispose()
    return $bmp
}

$sizes = @(256, 128, 64, 48, 32, 16)
$pngBytesList = New-Object System.Collections.Generic.List[byte[]]

foreach ($sz in $sizes) {
    $frame = Render-IconFrame -size $sz
    if ($sz -eq 256) {
        $frame.Save($previewPath, [System.Drawing.Imaging.ImageFormat]::Png)
    }
    $ms = New-Object System.IO.MemoryStream
    $frame.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $pngBytesList.Add($ms.ToArray())
    $ms.Dispose()
    $frame.Dispose()
}

$srcImg.Dispose()

# Write standard Windows multi-size ICO with embedded PNG payloads.
$fs = New-Object System.IO.FileStream($icoPath, [System.IO.FileMode]::Create, [System.IO.FileAccess]::Write)
$bw = New-Object System.IO.BinaryWriter($fs)

# ICONDIR header (6 bytes)
$bw.Write([uint16]0) # Reserved
$bw.Write([uint16]1) # Type: 1 = icon
$bw.Write([uint16]$sizes.Count)

$offset = 6 + (16 * $sizes.Count)
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $sz = $sizes[$i]
    $data = $pngBytesList[$i]
    $bDim = if ($sz -ge 256) { [byte]0 } else { [byte]$sz }
    $bw.Write($bDim)              # Width
    $bw.Write($bDim)              # Height
    $bw.Write([byte]0)            # Color count
    $bw.Write([byte]0)            # Reserved
    $bw.Write([uint16]1)          # Planes
    $bw.Write([uint16]32)         # Bit count
    $bw.Write([uint32]$data.Length)
    $bw.Write([uint32]$offset)
    $offset += $data.Length
}

for ($i = 0; $i -lt $sizes.Count; $i++) {
    $bw.Write($pngBytesList[$i])
}

$bw.Flush()
$bw.Dispose()
$fs.Dispose()

Write-Output "Generated: $icoPath ($((Get-Item $icoPath).Length) bytes)"
Write-Output "Preview:   $previewPath"
