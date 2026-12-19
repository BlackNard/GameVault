# Render the original SVGs (paths, strokes and matrix groups) using Windows WPF; no external graphics tools.
# Small sizes have their own simpler drawings, so the face stays readable in the tray.
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationCore,WindowsBase
$assets = Join-Path (Split-Path $PSScriptRoot -Parent) 'src/GameVault.App/Assets'
$culture = [Globalization.CultureInfo]::InvariantCulture
function Draw-Node($Node) {
    foreach ($child in $Node.ChildNodes) {
        if ($child.LocalName -eq 'g') {
            $m = [double[]]($child.transform -replace '^matrix\(|\)$','' -split ',' | ForEach-Object { [double]::Parse($_, $culture) })
            $context.PushTransform([System.Windows.Media.MatrixTransform]::new($m[0],$m[1],$m[2],$m[3],$m[4],$m[5]))
            Draw-Node $child
            $context.Pop()
        } elseif ($child.LocalName -eq 'path') {
            $converter = [System.Windows.Media.BrushConverter]::new()
            $fill = if ($child.GetAttribute('fill') -in '', 'none') { $null } else { $converter.ConvertFromInvariantString($child.GetAttribute('fill')) }
            $pen = $null
            if ($child.GetAttribute('stroke')) {
                $pen = [System.Windows.Media.Pen]::new($converter.ConvertFromInvariantString($child.GetAttribute('stroke')), [double]::Parse($child.GetAttribute('stroke-width'), $culture))
                $pen.StartLineCap = $pen.EndLineCap = 'Round'; $pen.LineJoin = 'Round'
            }
            $context.DrawGeometry($fill, $pen, [System.Windows.Media.Geometry]::Parse($child.GetAttribute('d')))
        }
    }
}
$frames = @()
foreach ($size in @(16,24,32,48,64,128,256)) {
    $file = if ($size -le 16) { 'GameVault-tiny.svg' } elseif ($size -le 32) { 'GameVault-small.svg' } else { 'GameVault.svg' }
    [xml]$svg = Get-Content -LiteralPath (Join-Path $assets $file) -Raw
    $visual = [System.Windows.Media.DrawingVisual]::new()
    $context = $visual.RenderOpen()
    try {
        $context.PushTransform([System.Windows.Media.ScaleTransform]::new($size/256.0,$size/256.0))
        Draw-Node $svg.DocumentElement
        $context.Pop()
    } finally { $context.Close() }
    $bitmap = [System.Windows.Media.Imaging.RenderTargetBitmap]::new($size,$size,96,96,[System.Windows.Media.PixelFormats]::Pbgra32)
    $bitmap.Render($visual)
    $encoder = [System.Windows.Media.Imaging.PngBitmapEncoder]::new()
    $encoder.Frames.Add([System.Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
    $stream = [IO.MemoryStream]::new()
    try {$encoder.Save($stream);$frames += [pscustomobject]@{Size=$size;Bytes=$stream.ToArray()}}finally{$stream.Dispose()}
}
$destination = [IO.File]::Create((Join-Path $assets 'GameVault.ico'))
$writer = [IO.BinaryWriter]::new($destination)
try {
    $writer.Write([uint16]0); $writer.Write([uint16]1); $writer.Write([uint16]$frames.Count)
    $offset = 6 + 16*$frames.Count
    foreach ($frame in $frames) {
        $dimension = if ($frame.Size -eq 256) {0} else {$frame.Size}
        $writer.Write([byte]$dimension); $writer.Write([byte]$dimension)
        $writer.Write([byte]0); $writer.Write([byte]0); $writer.Write([uint16]1); $writer.Write([uint16]32)
        $writer.Write([uint32]$frame.Bytes.Length); $writer.Write([uint32]$offset)
        $offset += $frame.Bytes.Length
    }
    foreach ($frame in $frames) {$writer.Write([byte[]]$frame.Bytes)}
} finally {$writer.Dispose()}
Write-Host 'Generated multi-size GameVault.ico (16–256px).'
