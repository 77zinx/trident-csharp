# Rename selected private identifiers only in the compile copy. Do not rename JSON fields or reflection targets.
$ErrorActionPreference='Stop'
$encoding=[Text.Encoding]::GetEncoding(28591)
$hostPath=Join-Path $PSScriptRoot 'ui/Web/Host.cs'
$source=$encoding.GetString([IO.File]::ReadAllBytes($hostPath))
foreach($symbol in 'AcceptGrant','EndSession','currentGrant','refreshing','activeKey','nextRefresh','Licensed','VerifyLicense','ExpireLicense','licenseBusy','OpenDeviceKey'){
    $pattern='\b'+$symbol+'\b'
    if(![regex]::IsMatch($source,$pattern)){throw "Missing private symbol $symbol"}
    $source=[regex]::Replace($source,$pattern,('_'+[Guid]::NewGuid().ToString('N')))
}
[IO.File]::WriteAllBytes((Join-Path $PSScriptRoot 'runtime/Host.build.cs'),$encoding.GetBytes($source))
