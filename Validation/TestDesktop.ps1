# Use the native preview and the two temporary dock windows. No installation.
[CmdletBinding()]
param([string]$Executable)
$ErrorActionPreference='Stop'
if(!$Executable){$Executable=Join-Path (Split-Path -Parent $PSScriptRoot) 'ArjeetsWorld.exe'}
$exe=(Resolve-Path -LiteralPath $Executable).Path
$tool=Join-Path $PSScriptRoot 'DockFixture.exe'
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /platform:x64 /optimize+ /r:System.Drawing.dll /r:System.Windows.Forms.dll "/win32icon:$PSScriptRoot\..\Source\World.ico" "/out:$tool" (Join-Path $PSScriptRoot 'DockFixture.cs')
if($LASTEXITCODE){throw 'Fixture build failed.'}
$location=Join-Path ([IO.Path]::GetTempPath()) ("ArjeetsWorld7-" + [Guid]::NewGuid().ToString('N'))
$folder=New-Item -ItemType Directory -Path $location
$png=Join-Path $folder.FullName 'Desktop.png'
$log=$png+'.checks.txt'
"Writing previews to $location"
$fixture=Start-Process -FilePath $tool -WindowStyle Hidden -ArgumentList ('"'+$log+'"') -PassThru
[void]$fixture.WaitForInputIdle(3000)
$preview=Start-Process -FilePath $exe -ArgumentList ('--export "' + $png + '"') -WindowStyle Hidden -PassThru
if(!$preview.WaitForExit(90000)){throw 'Preview exceeded 90 seconds.'}
if(Test-Path -LiteralPath "$png.error.txt"){
 Get-Content -LiteralPath "$png.error.txt"
 throw 'Preview failed.'
}
if(!$fixture.WaitForExit(5000)){throw 'Dock check did not finish.'}
$checks=Get-Content -LiteralPath $log
$checks | Where-Object {$_ -notmatch '^PASS'}
$count=@($checks | Where-Object {$_ -match '^PASS'}).Count
"$count checks passed"
if($preview.ExitCode -ne 0 -or $count -lt 207 -or !($checks -match '^PASS  Two fixture windows') -or !($checks -match '^PASS  Resume restored both disposable') -or ($checks -match '^FAIL')){
 throw 'The full set of checks did not complete. Review the report in the preview folder.'
}
