# Draw the same three strokes as the window header for Explorer and the taskbar.
Add-Type -AssemblyName System.Drawing
$icon = [System.IO.BinaryWriter]::new([System.IO.File]::Create((Join-Path $PSScriptRoot '..\build\studio.ico')))
try {
    $sizes = @(16,32,48,64,128,256)
    $icon.Write([uint16]0)
    $icon.Write([uint16]1)
    $icon.Write([uint16]$sizes.Length)
    $offset = 6+16*$sizes.Length
    $images = [System.Collections.Generic.List[byte[]]]::new()
    foreach ($size in $sizes) {
        $bitmap = [System.Drawing.Bitmap]::new($size,$size)
        $canvas = [System.Drawing.Graphics]::FromImage($bitmap)
        $canvas.SmoothingMode = 'AntiAlias'
        $canvas.ScaleTransform(($size/64),($size/64))
        $path = [System.Drawing.Drawing2D.GraphicsPath]::new()
        $path.AddArc(1,1,25,25,180,90)
        $path.AddArc(38,1,25,25,270,90)
        $path.AddArc(38,38,25,25,0,90)
        $path.AddArc(1,38,25,25,90,90)
        $path.CloseFigure()
        $brush = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(255,137,89))
        $canvas.FillPath($brush,$path)
        $pen = [System.Drawing.Pen]::new([System.Drawing.Color]::FromArgb(18,20,23),7)
        $pen.StartCap = 'Round'
        $pen.EndCap = 'Round'
        $canvas.DrawLine($pen,23,19,15,45)
        $canvas.DrawLine($pen,36,19,28,45)
        $pen.Color = [System.Drawing.Color]::FromArgb(255,230,217)
        $canvas.DrawLine($pen,49,19,41,45)
        $stream = [System.IO.MemoryStream]::new()
        $bitmap.Save($stream,[System.Drawing.Imaging.ImageFormat]::Png)
        $images.Add($stream.ToArray())
        $icon.Write([byte]($size%256))
        $icon.Write([byte]($size%256))
        $icon.Write([uint16]0)
        $icon.Write([uint16]1)
        $icon.Write([uint16]32)
        $icon.Write([uint32]$stream.Length)
        $icon.Write([uint32]$offset)
        $offset += $stream.Length
        $stream.Dispose()
        $brush.Dispose()
        $pen.Dispose()
        $path.Dispose()
        $canvas.Dispose()
        $bitmap.Dispose()
    }
    foreach ($data in $images) { $icon.Write($data) }
} finally { $icon.Dispose() }
