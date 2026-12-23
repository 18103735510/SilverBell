# Windows PowerShell 5.1. Validate with the same loader as the desktop companion.
param([Parameter(Mandatory=$true)][string]$Pack)
$ErrorActionPreference='Stop'
$source=Join-Path $PSScriptRoot '../source/FramePlayer.cs'
if(!('SilverPackCheck' -as [type])){
 $validator=@"
public static class SilverPackCheck {
 public static void Check(string folder){
  using(var player=new FramePlayer(folder)){
   if(player.Warnings.Count>0)throw new InvalidDataException(String.Join(Environment.NewLine,player.Warnings));
   if(player.Count==0)throw new InvalidDataException("No clips");
   Console.WriteLine("PASS validated clips: "+player.Count);
  }
 }
}
"@
 Add-Type -ReferencedAssemblies System.Drawing,System.Web.Extensions -TypeDefinition ((Get-Content -LiteralPath $source -Encoding UTF8 -Raw)+[Environment]::NewLine+$validator)
}
[SilverPackCheck]::Check((Resolve-Path -LiteralPath $Pack).Path)
