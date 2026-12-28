# Windows PowerShell 5.1. Validate with the same loader as the desktop companion.
param(
 [Parameter(Mandatory=$true)][string]$Pack,
 [ValidatePattern('^[a-zA-Z]:[\\/]')][string]$ImportTo,
 [ValidatePattern('^[0-9a-fA-F]{64}$')][string]$ExpectedManifestSha256
)
$ErrorActionPreference='Stop'
$source=Join-Path $PSScriptRoot '../source/FramePlayer.cs'
if(!('SilverPackCheck' -as [type])){
 $validator=Get-Content (Join-Path $PSScriptRoot 'AnimationPack.cs') -Encoding UTF8 -Raw
 Add-Type -ReferencedAssemblies System.Drawing,System.Web.Extensions -TypeDefinition ((Get-Content -LiteralPath $source -Encoding UTF8 -Raw)+[Environment]::NewLine+$validator)
}
$folder=(Resolve-Path -LiteralPath $Pack).ProviderPath
if($folder -notmatch '^[a-zA-Z]:[\\/]'){throw 'Local folder required'}
[SilverPackCheck]::Run($folder,$ImportTo,$ExpectedManifestSha256)
