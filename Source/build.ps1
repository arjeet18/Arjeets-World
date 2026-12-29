param([string]$Destination = "..\ArjeetsWorld.exe",[switch]$RenderArt)
$ErrorActionPreference="Stop"
Push-Location -LiteralPath $PSScriptRoot
try {
    $f = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
    $refs = @("System.Runtime","System.Runtime.InteropServices.WindowsRuntime","System.Runtime.WindowsRuntime","WPF\WindowsBase","WPF\PresentationCore","WPF\PresentationFramework","WPF\UIAutomationClient","WPF\UIAutomationTypes") | ForEach-Object {"/r:$f\$_.dll"}
    $refs += @("Media","Foundation","Storage") | ForEach-Object {"/r:$env:WINDIR\System32\WinMetadata\Windows.$_.winmd"}
    $resources = 0..7 | ForEach-Object {"/resource:..\Scenes\$_.jpg,Scene$_"}
    if ($RenderArt) {
        & "$f\csc.exe" /nologo /target:exe /platform:x64 /out:..\RenderArt.exe @refs /r:System.Xaml.dll Midnight.cs
        if ($LASTEXITCODE) {throw "Art build failed"}
        & "..\RenderArt.exe"
        if ($LASTEXITCODE) {throw "Art render failed"}
    }
    $sources = @("World.cs","Shell.cs","ControlCentre.cs","Desktop.cs","Native.cs","Glass.cs","Dock.cs","Finder.cs","Motion.cs","Panels.cs","Widgets.cs","Island.cs","Collections.cs","Launcher.cs","Checks.cs","Actions.cs","Flow.cs","Workspace.cs","Atelier.cs","Vista.cs","Six.cs","Spaces.cs","PanelsSix.cs","Extras.cs","TestsSix.cs","Living.cs","TimeView.cs","TimeTests.cs")
    & "$f\csc.exe" /nologo /codepage:65001 /platform:x64 /win32icon:World.ico /win32manifest:app.manifest /r:System.Xaml.dll /target:winexe /optimize+ "/out:$Destination" @refs @resources @sources /r:System.Security.dll /r:System.Management.dll /r:System.Web.Extensions.dll /r:System.Data.dll /r:Microsoft.CSharp.dll
    if ($LASTEXITCODE) {throw 'Build failed'}
} finally {
    Pop-Location
}
