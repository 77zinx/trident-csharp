# Trident Macro signing tools. AGPL-3.0-only. Keep the signing key in the maintainer profile.
param([string]$Build,[string]$Manifest)
$ErrorActionPreference='Stop'
$key=[Security.Cryptography.CngKey]::Open('Trident.Release.Signing.v1')
try{
 $signer=[Security.Cryptography.ECDsaCng]::new($key)
 $signer.HashAlgorithm=[Security.Cryptography.CngAlgorithm]::Sha256
 if([Convert]::ToBase64String($key.Export([Security.Cryptography.CngKeyBlobFormat]::EccPublicBlob)) -cne 'RUNTMSAAAAAwhMCUhL34esU+bblEzgA6QpPnocW45a5uWmePGB65uDtShKiR7pr/G6feM82lt3VhFsnnD7h6t/puMB6jkLlD'){throw 'Unexpected release signer'}
 if($Build){
  $path=(Resolve-Path -LiteralPath $Build).Path
  $list=@($path)
  foreach($name in 'Microsoft.Web.WebView2.Core.dll','Microsoft.Web.WebView2.WinForms.dll','WebView2Loader.dll','BouncyCastle.Cryptography.dll'){$list+=Join-Path $PSScriptRoot "runtime/$name"}
  foreach($name in 'index.html','app.js','styles.css','trident.png'){$list+=Join-Path $PSScriptRoot "ui/Web/public/$name"}
  $message="Trident-files-v1`n"+(($list | ForEach-Object {$sha=[Security.Cryptography.SHA256]::Create();try{[BitConverter]::ToString($sha.ComputeHash([IO.File]::ReadAllBytes($_))).Replace("-","")}finally{$sha.Dispose()}}) -join "`n")
 }elseif($Manifest){
  $r=$Manifest|ConvertFrom-Json
  $message=@('Trident-update-v1',$r.product,$r.version,$r.file,$r.sha256) -join "`n"
 }else{throw 'Expected build or manifest'}
 $sig=[Convert]::ToBase64String($signer.SignData([Text.Encoding]::UTF8.GetBytes($message)))
 if($Build){[IO.File]::WriteAllText($path+'.sig',$sig)}else{$sig}
}finally{if($signer){$signer.Dispose()};$key.Dispose()}
