param(
    [Parameter(Mandatory)][string]$OutputDirectory,
    [string]$UnityData = 'D:/Unity/2022.3.62f3c1/Editor/Data'
)
$ErrorActionPreference='Stop'
$output=[IO.Path]::GetFullPath($OutputDirectory)
[IO.Directory]::CreateDirectory($output)|Out-Null
$response=Join-Path $output 'tests.rsp'
$executable=Join-Path $output 'GitHubReleaseUpdatePolicyTests.exe'
$lines=[Collections.Generic.List[string]]::new()
$lines.Add('-noconfig')
$lines.Add('-nostdlib+')
$lines.Add('-target:exe')
$lines.Add('-out:"'+$executable+'"')
$lines.Add('-r:"'+(Join-Path $UnityData 'NetStandard/ref/2.1.0/netstandard.dll')+'"')
foreach($file in Get-ChildItem (Join-Path $UnityData 'NetStandard/compat/2.1.0/shims') -Recurse -Filter '*.dll'){$lines.Add('-r:"'+$file.FullName+'"')}
$lines.Add('"'+(Join-Path $PSScriptRoot '../Assets/Scripts/GitHubReleaseUpdatePolicy.cs')+'"')
$lines.Add('"'+(Join-Path $PSScriptRoot 'GitHubReleaseUpdatePolicyTests.cs')+'"')
[IO.File]::WriteAllLines($response,$lines)
& (Join-Path $UnityData 'NetCoreRuntime/dotnet.exe') (Join-Path $UnityData 'DotNetSdkRoslyn/csc.dll') ('@'+$response) | Tee-Object (Join-Path $output 'compile.log')
if($LASTEXITCODE -ne 0){throw 'Release policy compilation failed.'}
& (Join-Path $UnityData 'MonoBleedingEdge/bin/mono.exe') $executable | Tee-Object (Join-Path $output 'tests.log')
if($LASTEXITCODE -ne 0){throw 'Release policy tests failed.'}
