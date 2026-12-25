# Offline checks only. No input, network or client attachment.
param([string]$Executable=(Join-Path $PSScriptRoot '..\..\trident-csharp.exe'))
$ErrorActionPreference='Stop'
$assembly=[Reflection.Assembly]::Load([IO.File]::ReadAllBytes((Resolve-Path -LiteralPath $Executable)))
$t=$assembly.GetType("StandardController")
$d=New-Object 'System.Collections.Generic.Dictionary[string,double]'
@{prediction_strength=7.5;neutral_duty_cycle=.5;close_threshold=.01;velocity_damping=38;proportional_gain=.42;derivative_gain=.55;edge_boundary=.1}.GetEnumerator()|ForEach-Object {$d.Add($_.Key,$_.Value)}
$c=$t.GetConstructors('Instance,NonPublic')[0]
$m=$t.GetMethod("Update",[Reflection.BindingFlags]"Instance,NonPublic")
foreach($case in @(@(.5,.05,$true),@(.5,.95,$false),@(.8,.5,$true),@(.2,.5,$false),@(.5,.5,$false))){
 $controller=$c.Invoke(@($d.PSObject.BaseObject))
 if($m.Invoke($controller,@($case[0],$case[1])) -ne $case[2]){throw 'controller failed'}
}
if(!$m.Invoke($controller,@(.5,.5))){throw 'PWM failed'}
$controller=$c.Invoke(@($d.PSObject.BaseObject))
$null=$m.Invoke($controller,@(.55,.47))
if($m.Invoke($controller,@(.55,.5))){throw 'brake failed'}
'7 controller checks passed'

$joint=$assembly.GetType('ReadonlySession').GetMethod('DualCentre',[Reflection.BindingFlags]'Static,NonPublic')
foreach($case in @(@(140,160,.5),@(105,110,.125),@(190,195,.875),@(130,180,-1),@(150,150,.5))){
 $v=$joint.Invoke($null,@([double]100,[double]100,[double]20,[double]$case[0],[double]$case[1]))
 if([Math]::Abs($v-$case[2]) -gt .00001){throw "incorrect joint $v"}
}
'5 Halibut checks passed'
$flags=[Reflection.BindingFlags]'Static,NonPublic'
$s=$assembly.GetType('ReadonlySession')
$food=$s.GetMethod('FoodAllowed',$flags)
foreach($case in @(@('Use',$false,$true),@('Buy 1,500 C$',$true,$true),@('Buy 500 C$',$false,$false),@('Buy 25 Robux',$true,$false),@('Buy 25 R$',$true,$false),@('',$true,$false),@('Buy 5 C$ or 5 Robux',$true,$false))){
 if($food.Invoke($null,@($case[0],$case[1])) -ne $case[2]){throw "food $case"}
}
'7 label checks passed'
$m=$s.GetMethod('InWindow',$flags)
foreach($case in @(@(19,0,$true),@(25,0,$false),@(91,1,$false),@(90,2,$true),@(80,3,$true),@(175,4,$true),@(181,4,$false))){
 if($m.Invoke($null,@([double]$case[0],$case[1])) -ne $case[2]){throw 'lullaby failed'}
}
'7 lullaby checks passed'
$inputType=$assembly.GetType('FishingRun+Input')
if([Runtime.InteropServices.Marshal]::SizeOf([type]$inputType) -ne 40){throw 'Win64 input size'}
'Win64 input layout size passed'
Add-Type -AssemblyName System.Web.Extensions
$snap=[Activator]::CreateInstance($assembly.GetType('FishingSnapshot'),$true)
(New-Object System.Web.Script.Serialization.JavaScriptSerializer).Serialize($snap)
$method=$s.GetMethod("HasMutation",$flags)
foreach($p in @(@("Shiny Mythical","mythical",$true),@("NotMythical","Mythical",$false),@("Ancient Depth","Ancient Depth",$true),@("Imaginary","",$false),@($null,"Darkened",$false),@("","Sparkling",$false))){
 if($method.Invoke($null,@($p[0],$p[1])) -ne $p[2]){throw "mutation failed"}
}
$combo="Hexed"+[char]10+"Shiny"+[char]10+"Sparkling"+[char]10+"Alpha"+[char]10+"Giant"
foreach($p in @(@("Sparkling Giant Shiny Alpha Hexed",$combo,$true),@("Shiny Sparkling Giant Hexed",$combo,$false),@("Big Shiny Alpha Sparkling Hexed",$combo,$false),@("Mythical Shiny","Shiny",$true),@("Giant","Big",$false),@("Big Alpha","Big",$true))){
 if($method.Invoke($null,@($p[0],$p[1])) -ne $p[2]){throw "combined appraisal target failed"}
}
'12 appraisal checks passed'
$parse=$assembly.GetType("TridentWebHost").GetMethod('ParseKey',$flags)
foreach($p in @(@("F1",112,16384),@("^+Z",90,16390),@("!F3",114,16385),@("PgDn",34,16384),@("Numpad7",103,16384))){
 $values=@($p[0],[uint32]0)
 if($parse.Invoke($null,$values) -ne $p[1] -or $values[1] -ne $p[2]){throw "shortcut failed"}
}
foreach($invalid in @("F25","^F8","^+F12","^F10","^!^x","invalid")){
 $reject=$false
 try{$null=$parse.Invoke($null,@($invalid,[uint32]0))}catch{$reject=$true}
 if(!$reject){throw "bad shortcut accepted"}
}
'11 hotkey checks passed'
$flags=[Reflection.BindingFlags]'Static,NonPublic'
$ini=$assembly.GetType('TridentWebHost').GetMethod('ImportTide',$flags)
$settings=$ini.Invoke($null,@("[Totems]`ntime=Day`nselected=Sundial Totem|Clearcast Totem`nsundial_wait_sec=20`n[Aquarium]`nminutes=55`nrestock=1"))
if(!$settings['totem-0'] -or !$settings['totem-3'] -or $settings['aquarium-minutes'] -ne 55 -or $settings.ContainsKey('aquarium-restock')){throw 'INI import failed'}
$work=Join-Path ([IO.Path]::GetTempPath()) ([IO.Path]::GetRandomFileName())
$catalog=$assembly.GetType('OffsetCatalog').GetConstructors()[0].Invoke([object[]]@([string](Join-Path $work 'settings\offsets')))
$source=Join-Path $work 'library'
[void][IO.Directory]::CreateDirectory($source)
$catalog.SetSource($source)
$build='version-12345678'
$path=Join-Path $source ($build+'.json')
if($null -ne $catalog.Candidate($build)){throw 'missing candidate'}
[IO.File]::WriteAllText($path,'{"version":"version-12345678","offsets":{"Test":{"Sample":2}}}')
$item=$catalog.Candidate($build)
$catalog.Save($item,$false)
[IO.File]::WriteAllText($path,'{"version":"version-12345679","offsets":{"Test":{"Sample":1}}}')
$refused=$false
try{$null=$catalog.Candidate($build)}catch{$refused=$true}
if(!$refused){throw 'accepted mismatched build'}
$refused=$false
try{$catalog.Save($item,$false)}catch{$refused=$true}
if(!$refused -or $catalog.LoadVersion($build).Entries -ne 1){throw 'existing JSON overwritten'}
$release=$assembly.GetType('TridentRelease')
$files=$release.GetField('files',$flags).GetValue($null)
$apply=$release.GetMethod('Apply',$flags)
$target=Join-Path $work 'p'
$new=Join-Path $work 'new'
$trust=$assembly.GetType('ReleaseTrust')
$payload=$trust.GetField('Payload',$flags).GetValue($null)
$checkFiles=$trust.GetMethod('Check',$flags)
$root=Split-Path (Split-Path $PSScriptRoot)
foreach($dir in $target,$new){
 foreach($relative in $files){
    $file=Join-Path $dir $relative
    [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($file))
    if($relative -eq 'trident-csharp.exe'){Copy-Item -LiteralPath (Join-Path $root 'trident-csharp.exe') -Destination $file}
    elseif($relative -eq 'Resources/release.sig' -and (Test-Path "$Executable.sig")){Copy-Item -LiteralPath "$Executable.sig" -Destination $file}
    elseif($relative -in $payload -or $relative -eq 'Resources/release.sig'){Copy-Item -LiteralPath (Join-Path $root $relative) -Destination $file}
    else{[IO.File]::WriteAllText($file,$dir)}
 }
}
$protected=Join-Path $target 'Resources\settings\my-profile.json'
[void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($protected))
[IO.File]::WriteAllText($protected,'preserve')
$badFile=Join-Path $new 'Resources/ui/Web/public/app.js'
[IO.File]::AppendAllText($badFile,'tampered')
$denied=$false
try{$checkFiles.Invoke($null,@($new.ToString()))}catch{Write-Output $_.Exception.GetBaseException().Message;if($_.Exception.GetBaseException() -is [IO.InvalidDataException] -and $_.Exception.GetBaseException().Message -ceq 'Modified client detected. Please redownload Trident Macro to use it.'){$denied=$true}}
if(!$denied){throw 'Modified UI was accepted or returned the wrong warning'}
Copy-Item -LiteralPath (Join-Path $target 'Resources/ui/Web/public/app.js') -Destination $badFile -Force
foreach($rollback in $false,$true){
 $null=$apply.Invoke($null,[object[]]@([string]$new,[string]$target,[bool]$rollback))
 $expect=if($rollback){$target}else{$new}
 foreach($file in $files){if($file -in $payload -or $file -eq "Resources/release.sig"){continue};if([IO.File]::ReadAllText((Join-Path $target $file)) -ne $expect){throw "Bad update $file"}}
 if([IO.File]::ReadAllText($protected) -ne 'preserve'){throw 'Settings changed'}
}
if($files -notcontains 'README.md' -or $files -contains 'Resources/README.md'){throw 'Unexpected README location'}
Move-Item -LiteralPath "$target/README.md" -Destination "$target/Resources/README.md"
$snapshot=$apply.Invoke($null,[object[]]@([string]$new,[string]$target,$false))
if((Test-Path "$target/Resources/README.md") -or [IO.File]::ReadAllText("$target/README.md") -ne $new){throw 'Legacy README upgrade failed'}
Move-Item -LiteralPath "$snapshot/README.md" -Destination "$snapshot/Resources/README.md"
$null=$apply.Invoke($null,[object[]]@([string]$new,[string]$target,$true))
if([IO.File]::ReadAllText("$target/README.md") -ne $target){throw 'Legacy README rollback failed'}
'Legacy README upgrade and rollback passed'
'INI import, matching builds, update, rollback and settings preservation passed'
$online=$assembly.GetType('TridentOnline')
$parseFeed=$online.GetMethod('Parse',$flags)
$validate=$online.GetMethod('Verify',$flags)
$address=$online.GetMethod('Address',$flags)
$sum='0'*64
$manifest='{"product":"Trident-CSharp","version":"1.0.1","file":"Trident-CSharp-1.0.1.zip","sha256":"'+$sum+'"}'
$unsigned=$manifest
$manifest=$manifest.TrimEnd('}')+',"signature":"YOUPoXy58gb2H2Dt7FuEBQoHIuL3VEzlFykhgcjCP85RIoGrSI3om87zFUBXmWWoWrTxLqQ3gwx0fM02gfjiLA=="}'
$release=$parseFeed.Invoke($null,@($manifest))
foreach($bad in @($unsigned,$manifest.Replace($sum,('1'*64)),$manifest.Replace('Trident-CSharp','AutoHotkey'),$manifest.Replace('1.0.1.zip','1.0.2.zip'),$manifest.Replace($sum,'bad'))){
 $refused=$false
 try{$null=$parseFeed.Invoke($null,@($bad))}catch{$refused=$true}
 if(!$refused){throw 'accepted an invalid release manifest'}
}
foreach($bad in 'http://example.org/release.json','https://localhost/file','https://user:pass@example.org/release.json'){
 $refused=$false
 try{$null=$address.Invoke($null,@($bad))}catch{$refused=$true}
 if(!$refused){throw 'unsafe address'}
}
$refused=$false
try{$validate.Invoke($null,@($release,[byte[]](80,75,3,4,5)))}catch{$refused=$true}
if(!$refused){throw 'accepted a modified file'}
$probe=[Activator]::CreateInstance($assembly.GetType('ProbeResult'),$true)
$probe.status='Fisch detected'
$keep=$online.GetMethod('MissingBuild',$flags).Invoke($null,@('unused',$probe,$false))
if(![Object]::ReferenceEquals($keep,$probe)){throw 'existing local result not preserved'}
'Release format, URL, altered package and local priority checks passed'

# Long session and mid-run rotation, using only the temporary test folder.
$loggerType=$assembly.GetType('FishingLog')
$logger=$loggerType.GetConstructors('NonPublic,Instance')[0].Invoke(@([string]$work))
$stage=$loggerType.GetMethod('Stage',[Reflection.BindingFlags]'NonPublic,Instance')
$finish=$loggerType.GetMethod('Finish',[Reflection.BindingFlags]'NonPublic,Instance')
$active=Join-Path $work 'Fishing.log'
$previous=Join-Path $work 'Fishing.previous.log'
$lastStop=Join-Path $work 'Fishing.last-stop.txt'
foreach($i in 1..1100){$stage.Invoke($logger,@("Event $i"))}
$stage.Invoke($logger,@('Event 1100'))
if([IO.File]::ReadAllLines($active).Length -ne 1100){throw 'Session truncated or duplicate stage'}
[IO.File]::AppendAllText($active,('z'*524288))
$stage.Invoke($logger,@('Reeling'))
$finish.Invoke($logger,@('Roblox lost focus or closed.'))
if(![IO.File]::ReadAllText($previous).Contains('Event 1100')){throw 'Missing archive'}
$reason=[IO.File]::ReadAllText($lastStop)
if(!$reason.Contains('Roblox lost focus or closed. | Last activity: Reeling') -or ![IO.File]::ReadAllText($active).Contains($reason)){throw 'Missing stop'}
[IO.File]::AppendAllText($active,('z'*524288))
$stage.Invoke($logger,@('Casting'))
if([IO.File]::ReadAllText($lastStop) -ne $reason){throw 'Lost previous stop'}
$finish.Invoke($logger,@('Stopped by start/stop hotkey'))
if(![IO.File]::ReadAllText($lastStop).Contains('hotkey | Last activity: Casting')){throw 'Missing stop source'}
'1100 entries, duplicate suppression, two rotations and stop reasons passed'

# Verify fractional zoom using the same helper as the live WebView.
$zoomMethod=$assembly.GetType('TridentWebHost').GetMethod('InterfaceZoom',[Reflection.BindingFlags]'Static,NonPublic')
foreach($sizeCase in @(@(720,490,0.90),@(792,539,0.99),@(900,613,1.125),@(1080,735,1.35),@(1440,735,1.35),@(1440,980,1.80))){
    $actualZoom=$zoomMethod.Invoke($null,@($sizeCase[0],$sizeCase[1],720,490))
    if([Math]::Abs($actualZoom-$sizeCase[2]) -gt 0.00001){throw "Unexpected zoom $actualZoom at $sizeCase"}
}
'Fractional resize checks passed'

# Exercise the production scheduler with the four dropdown categories.
$flags=[Reflection.BindingFlags]'Static,NonPublic'
$runType=$assembly.GetType('FishingRun')
$makeQueue=$runType.GetMethod('TotemQueue',$flags)
$choices=New-Object 'System.Collections.Generic.Dictionary[string,double]'
$attempted=New-Object 'System.Collections.Generic.HashSet[int]'
$retry=New-Object 'long[]' 14
foreach($id in 0,1,8,20){$choices["totem-$id"]=1}
function AssertTridentQueue([string]$expected){
 $actual=$makeQueue.Invoke($null,@($choices.psobject.BaseObject,$attempted.psobject.BaseObject,$retry.psobject.BaseObject,[long]0))
 if(($actual.ToArray() -join ',') -ne $expected){throw "Incorrect totem order, expected $expected"}
}
AssertTridentQueue '0,1,8,11'
$retry[1]=60000
AssertTridentQueue '0,8,11'
[void]$attempted.Add(8)
AssertTridentQueue '0,11'
$choices.Clear()
foreach($id in 0,7,4,34){$choices["totem-$id"]=1}
AssertTridentQueue '0,7,4,13'
$guard=$assembly.GetType('ReadonlySession').GetMethod('ProtectedEvent',$flags)
if(!$guard.Invoke($null,@('starfall',11,-1)) -or $guard.Invoke($null,@('starfall',11,8)) -or !$guard.Invoke($null,@('rainbow',11,8)) -or !$guard.Invoke($null,@('starfall',1,8))){throw 'Server protection regression'}
$pick=$runType.GetMethod('NextPreCastAction',$flags)
foreach($case in @(@($true,$true,$true,'totems'),@($false,$true,$true,'recharge'),@($false,$false,$true,'aquarium'),@($false,$false,$false,'cast'))){
 if($pick.Invoke($null,@(,([string[]]@('cast','totems','recharge','totems','aquarium','totems','recharge','totems')))+$case[0..2]) -ne $case[3]){throw 'Pre-cast priority regression'}
}
'Totem order, deferral, protection and pre-cast scheduling passed'

$settle=$runType.GetMethod('TotemSettleMs',$flags)
foreach($elapsedMs in 0,700,1999,2000,2100,3000,12000){
    $waitMs=$settle.Invoke($null,@([long]$elapsedMs))
    if($waitMs -ne [Math]::Max(0,2000-$elapsedMs)){throw 'Totem spacing regression'}
}
'Totem spacing checks passed'
$returnConfig=New-Object "System.Collections.Generic.Dictionary[string,double]"
@{prediction_strength=7.5;neutral_duty_cycle=.5;close_threshold=.01;velocity_damping=38;proportional_gain=.42;derivative_gain=.55;edge_boundary=.1}.GetEnumerator()|ForEach-Object {$returnConfig.Add($_.Key,$_.Value)}
$t=$assembly.GetType('StandardController')
$steer=$t.GetMethod('Steer',[Reflection.BindingFlags]'Instance,NonPublic')
$baseTravel=0.0
$returnTravel=0.0
foreach($direction in -1,1){
 foreach($speed in .012,.020,.030){
  foreach($withMarker in $false,$true){
   $ctrl=$t.GetConstructors('Instance,NonPublic')[0].Invoke(@($returnConfig.psobject.BaseObject))
   $x=0.5
   $v=$direction*$speed
   $target=.5+.08*$direction
   $markerId=if($withMarker){[long]42}else{[long]0}
   $null=$steer.Invoke($ctrl,@($target,($x-$v),$markerId,[long]100))
   for($i=0;$i -lt 45;$i++){
    $right=$steer.Invoke($ctrl,@($target,$x,[long]0,[long](116+16*$i)))
    $v=.94*$v+$(if($right){.002}else{-.002})
    $x+=$v
    if($withMarker){$returnTravel+=[Math]::Abs($v)}else{$baseTravel+=[Math]::Abs($v)}
   }
   if($withMarker -and [Math]::Abs($x-$target) -gt .03){throw 'Return did not settle'}
   if(!$steer.Invoke($ctrl,@(.95,$x,[long]99,[long]850))){throw 'New event missed'}
  }
 }
}
if($returnTravel -ge $baseTravel){throw 'Excessive return travel'}
"Simulated bar travel $baseTravel -> $returnTravel"
# Verify the compiled client's policy with synthetic grants. No keys or network.
foreach($dep in "Microsoft.Web.WebView2.Core","Microsoft.Web.WebView2.WinForms"){[void][Reflection.Assembly]::LoadFrom((Resolve-Path "$PSScriptRoot/../runtime/$dep.dll"))}
$hostType=$assembly.GetType('TridentWebHost')
$replyType=$assembly.GetType('TridentWebHost+DeviceReply')
$validGrant=$hostType.GetMethod('ValidGrant',$flags)
$grant=[Activator]::CreateInstance($replyType,$true)
$grant.status='ok'
$grant.nonce='fixed'
$grant.issued=10000
$grant.until=10600
$grant.expires=12000
$grant.schedule=[string[]]@('cast','totems','recharge','totems','aquarium','totems','recharge','totems')
function Test-TridentGrant([string]$nonce,[long]$now,[bool]$expect){
 if($validGrant.Invoke($null,@($grant,$nonce,$now)) -ne $expect){throw 'Unexpected session decision'}
}
Test-TridentGrant fixed 10001 $true
Test-TridentGrant stale 10001 $false
Test-TridentGrant fixed 10600 $false
$grant.until=10601
Test-TridentGrant fixed 10001 $false
$grant.until=10600
$grant.status='invalid'
Test-TridentGrant fixed 10001 $false
$grant.status='ok'
$grant.expires=10599
Test-TridentGrant fixed 10001 $false
$grant.expires=12000
$grant.schedule=$null
Test-TridentGrant fixed 10001 $false
'7 client grant checks passed'


$cachePath=[string] (Join-Path ([IO.Path]::GetTempPath()) ([guid]::NewGuid().ToString()+'.bin'))
$saveKeyMethod=$hostType.GetMethod('SaveKey',$flags)
$readKeyMethod=$hostType.GetMethod('ReadSavedKey',$flags)
try{
 foreach($sample in 'test-first-key','test-second-key'){
   if(!$saveKeyMethod.Invoke($null,@($cachePath,$sample))){throw 'Save failed'}
   if([Text.Encoding]::ASCII.GetString([IO.File]::ReadAllBytes($cachePath)).Contains($sample)){throw 'Plaintext key'}
   if($readKeyMethod.Invoke($null,@($cachePath)) -ne $sample){throw 'Restore failed'}
 }
 [IO.File]::WriteAllText($cachePath,'damaged')
 if($readKeyMethod.Invoke($null,@($cachePath)) -or (Test-Path $cachePath)){throw 'Bad cache handling'}
 'Saved key checks passed'
}finally{[IO.File]::Delete($cachePath)}
