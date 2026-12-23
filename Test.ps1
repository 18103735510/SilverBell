$ErrorActionPreference='Stop'
$work=Join-Path ([IO.Path]::GetTempPath()) ('SilverBell-test-'+[guid]::NewGuid().ToString("N"))
Copy-Item (Join-Path $PSScriptRoot 'source') $work -Recurse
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
 Invoke-TestStep '.\build.cmd'
 # Verify the newly compiled binary in an isolated copy, not just the tracked release.
 $stage=Join-Path $work 'package'
 New-Item -ItemType Directory -Path $stage|Out-Null
 foreach($folder in '.agents','plugins'){
  Copy-Item (Join-Path $PSScriptRoot $folder) -Destination $stage -Recurse
 }
 $packaged=Join-Path $stage 'plugins\silverbell\bin\DragonDock.exe'
 Copy-Item .\DragonDock.exe -Destination $packaged -Force
 $assembly=[Reflection.Assembly]::Load([IO.File]::ReadAllBytes($packaged))
 $resources=$assembly.GetManifestResourceNames()
 if($resources.Count -ne 2 -or 'pet.png' -notin $resources -or 'extra.png' -notin $resources){
  throw 'Unexpected embedded character resources'
 }
 & (Join-Path $PSScriptRoot 'Verify.ps1') -Root $stage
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
 & (Join-Path $PSScriptRoot 'Verify.ps1') -Root $PSScriptRoot
}finally{Pop-Location;Write-Host "Test files: $work"}

