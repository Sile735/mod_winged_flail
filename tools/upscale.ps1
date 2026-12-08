# Nearest-neighbour enlargement on a mid-grey background, to look at small sprites
param([string]$In, [string]$Out, [int]$Scale = 5)
Add-Type -AssemblyName System.Drawing
$s = [System.Drawing.Bitmap]::FromFile($In)
$b = New-Object System.Drawing.Bitmap ($s.Width*$Scale), ($s.Height*$Scale)
$g = [System.Drawing.Graphics]::FromImage($b)
$g.Clear([System.Drawing.Color]::FromArgb(255,140,130,110))
$g.InterpolationMode = 'NearestNeighbor'; $g.PixelOffsetMode = 'Half'
$g.DrawImage($s, 0, 0, $b.Width, $b.Height)
$b.Save($Out, [System.Drawing.Imaging.ImageFormat]::Png)
