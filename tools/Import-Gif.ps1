# Offline conversion of an authorized transparent GIF. Never replace a pack or a source file.
param(
 [Parameter(Mandatory=$true)][string]$Gif,
 [Parameter(Mandatory=$true)][ValidatePattern('^[a-z][a-z0-9_]*$')][string]$Action,
 [Parameter(Mandatory=$true)][ValidateSet('idle','work','low','done','happy','sleep','medal')][string]$Fallback,
 [Parameter(Mandatory=$true)][string]$Destination,
 [switch]$Loop
)
$ErrorActionPreference='Stop'
$inputFile=Get-Item -LiteralPath $Gif
if($inputFile.Extension -ine '.gif' -or $inputFile.Length -gt 64MB){throw 'Expected a local GIF up to 64 MiB.'}
$target=$ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Destination)
if(Test-Path -LiteralPath $target){throw 'Choose a new output directory.'}
$parent=Split-Path -Parent $target
if(!(Test-Path -LiteralPath $parent -PathType Container)){throw 'Destination parent must already exist.'}
$probe=(Get-Command ffprobe.exe -CommandType Application|Select-Object -First 1).Source
$decoder=(Get-Command ffmpeg.exe -CommandType Application|Select-Object -First 1).Source
# GIF delays are in hundredths of a second. Disable loop expansion and timestamp resampling.
$opts=@('-v','error','-f','gif','-ignore_loop','1','-min_delay','1','-i',$inputFile.FullName)
$json=& $probe @opts -select_streams v:0 -show_entries 'stream=width,height:frame=duration_time,pkt_duration_time' -of json
if($LASTEXITCODE){throw 'Cannot read GIF.'}
$info=($json -join [Environment]::NewLine)|ConvertFrom-Json
$n=$info.frames.Count
$w=$info.streams[0].width
$h=$info.streams[0].height
if($n -lt 1 -or $n -gt 600 -or $w -gt 2048 -or $h -gt 2048 -or 4L*$w*$h*$n -gt 192MB){throw 'GIF exceeds frame budget.'}
$frames=@(for($i=0;$i -lt $n;$i++){
 $item=$info.frames[$i]
 $seconds=if($item.duration_time){$item.duration_time}else{$item.pkt_duration_time}
 $ms=[int][Math]::Round(1000*[double]::Parse($seconds,[cultureinfo]::InvariantCulture))
 if($ms -lt 1 -or $ms -gt 60000){throw 'Invalid frame duration.'}
 [ordered]@{file=('{0}/{1:D4}.png' -f $Action,$i);ms=$ms}
})
$stage=Join-Path $parent ('.silver-stage-'+[guid]::NewGuid().ToString('N'))
$dir=New-Item -ItemType Directory -Path (Join-Path $stage $Action)
# ffmpeg's GIF decoder composites partial frames with disposal before emitting RGBA.
& $decoder @opts -nostdin -xerror -map 0:v:0 -vsync 0 -pix_fmt rgba -start_number 0 (Join-Path $dir.FullName '%04d.png')
if($LASTEXITCODE -or @(Get-ChildItem -LiteralPath $dir.FullName -Filter '*.png').Count -ne $n){throw "Decode failed. Inspect $stage"}
$clips=@{}
$clips[$Action]=[ordered]@{loop=[bool]$Loop;fallback=$Fallback;frames=$frames}
$manifest=[ordered]@{version=1;clips=$clips}|ConvertTo-Json -Depth 8
[IO.File]::WriteAllText((Join-Path $stage 'manifest.json'),$manifest,[Text.UTF8Encoding]::new($false))
& (Join-Path $PSScriptRoot 'Test-Animation.ps1') -Pack $stage
[IO.Directory]::Move($stage,$target)
Write-Output "Created $target ($n complete frames)."
