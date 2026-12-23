# Synthetic 2x2 GIF89a: three one-pixel updates. Second update uses restore-to-background.
$ErrorActionPreference='Stop'
$root=(New-Item -Type Directory (Join-Path ([IO.Path]::GetTempPath()) ("silver-gif-"+[guid]::NewGuid().ToString("N")))).FullName
$hex='47 49 46 38 39 61 02 00 02 00 81 00 00 00 00 00 FF 00 00 00 00 FF FF FF FF '+
 '21 F9 04 05 04 00 00 00 2C 00 00 00 00 01 00 01 00 00 02 02 4C 01 00 '+
 '21 F9 04 09 0B 00 00 00 2C 01 00 00 00 01 00 01 00 00 02 02 54 01 00 '+
 '21 F9 04 05 07 00 00 00 2C 01 00 01 00 01 00 01 00 00 02 02 4C 01 00 3B'
$gif=Join-Path $root 'blocks.gif'
[IO.File]::WriteAllBytes($gif,[byte[]]($hex.Split(' ')|ForEach-Object {[Convert]::ToByte($_,16)}))
$pack=Join-Path $root 'animations'
& "$PSScriptRoot/Import-Gif.ps1" -Gif $gif -Action work -Fallback work -Destination $pack -Loop
$clip=(Get-Content "$pack/manifest.json" -Raw|ConvertFrom-Json).clips.work
if(($clip.frames.ms -join ',') -ne '40,110,70' -or !$clip.loop){throw 'Timing mismatch'}
Add-Type -AssemblyName System.Drawing
for($i=0;$i -lt 3;$i++){
 $b=[Drawing.Bitmap]::new((Join-Path $pack $clip.frames[$i].file))
 try {
  if($b.Width -ne 2 -or $b.Height -ne 2 -or $b.GetPixel(0,0).R -ne 255){throw 'Lost first update'}
  if($i -eq 1 -and $b.GetPixel(1,0).B -ne 255){throw 'Lost second update'}
  if($i -eq 2 -and ($b.GetPixel(1,0).A -ne 0 -or $b.GetPixel(1,1).R -ne 255)){throw 'Wrong disposal'}
 }finally{$b.Dispose()}
}
Write-Output "PASS GIF composite, transparency, disposal and irregular delays. Fixture: $root"
