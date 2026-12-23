$ErrorActionPreference='Stop'
$work=Join-Path ([IO.Path]::GetTempPath()) ('SilverBell-test-'+[guid]::NewGuid().ToString("N"))
Copy-Item (Join-Path $PSScriptRoot 'source') $work -Recurse
Copy-Item (Join-Path $PSScriptRoot 'fixtures/session.json') $work
Push-Location $work
function Invoke-TestStep([string]$tool,[string[]]$parameters=@()){
 & $tool @parameters
 if($LASTEXITCODE -ne 0){throw "$tool exited $LASTEXITCODE"}
}
try {
 $compiler="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
 Copy-Item (Join-Path $PSScriptRoot 'setup\WindowState*.cs') $work
 Invoke-TestStep $compiler @('/nologo','WindowStateTest.cs','WindowState.cs')
 Invoke-TestStep '.\WindowStateTest.exe'
 Invoke-TestStep $compiler @('/nologo','/r:System.Web.Extensions.dll','CapsuleTest.cs','Capsule.cs')
 Invoke-TestStep '.\CapsuleTest.exe'
 Invoke-TestStep $compiler @('/nologo','BellLayoutTest.cs','BellLayout.cs')
 Invoke-TestStep '.\BellLayoutTest.exe'
 Invoke-TestStep $compiler @('/nologo','GreetingClockTest.cs','GreetingClock.cs')
 Invoke-TestStep '.\GreetingClockTest.exe'
 Invoke-TestStep $compiler @('/nologo','/r:System.Web.Extensions.dll','FramePlayerTests.cs','FramePlayer.cs')
 Invoke-TestStep '.\FramePlayerTests.exe'
 $sample=Get-Content (Join-Path $PSScriptRoot 'fixtures/frames.json') -Raw|ConvertFrom-Json
 $pack=New-Item -ItemType Directory (Join-Path $work 'synthetic-pack')
 foreach($png in $sample.files.psobject.Properties){
  [IO.File]::WriteAllBytes((Join-Path $pack.FullName $png.Name),[Convert]::FromBase64String($png.Value))
 }
 $sample.manifest|ConvertTo-Json -Depth 10|Set-Content (Join-Path $pack.FullName 'manifest.json') -Encoding Ascii
 & (Join-Path $PSScriptRoot 'tools/Test-Animation.ps1') -Pack $pack.FullName
 Invoke-TestStep '.\build.cmd'
 $assembly=[Reflection.Assembly]::Load([IO.File]::ReadAllBytes((Join-Path $work 'DragonDock.exe')))
 $resources=$assembly.GetManifestResourceNames()
 if($resources.Count -ne 2 -or 'pet.png' -notin $resources -or 'extra.png' -notin $resources){
  throw 'Unexpected embedded character resources'
 }
 Invoke-TestStep '.\check.cmd'
 Invoke-TestStep '.\Check.exe'
 Invoke-TestStep '.\screen.cmd'
 Invoke-TestStep '.\ScreenTest.exe'
 Invoke-TestStep '.\probe.cmd'
 Invoke-TestStep '.\Probe.exe'
 Invoke-TestStep '.\limits.cmd'
 Invoke-TestStep '.\LimitTests.exe'
 Invoke-TestStep $compiler @('/nologo','RateTest.cs','RateWindow.cs')
 Invoke-TestStep '.\RateTest.exe'
 Invoke-TestStep $compiler @('/nologo','TimingTest.cs','CelTiming.cs')
 Invoke-TestStep '.\TimingTest.exe'
 & (Join-Path $PSScriptRoot 'setup/Build.ps1') -Test -Output (Join-Path $work 'dist')
}finally{Pop-Location;Write-Host "Test files: $work"}

