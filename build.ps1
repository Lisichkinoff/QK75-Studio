param([switch]$Test,[switch]$UsbCheck,[switch]$WindowCheck)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$framework = Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319'
$compiler = Join-Path $framework 'csc.exe'
$flags=@('/nologo','/codepage:65001','/optimize+','/r:System.Web.Extensions.dll',"/r:$framework\WPF\PresentationFramework.dll","/r:$framework\WPF\PresentationCore.dll","/r:$framework\WPF\WindowsBase.dll",'/r:System.Xaml.dll')
New-Item -ItemType Directory -Force build | Out-Null
& .\src\Icon.ps1
& $compiler @flags /target:winexe /win32icon:build\studio.ico /out:QK75-Studio.exe src\*.cs
if($LASTEXITCODE -ne 0){throw 'Compilation failed'}
if($Test){
    & $compiler @flags /target:exe /main:Tests /out:build\Tests.exe src\*.cs tests\*.cs
    if($LASTEXITCODE -ne 0){throw 'Test compilation failed'}
    & .\build\Tests.exe
    if($LASTEXITCODE -ne 0){throw 'Tests failed'}
    & .\QK75-Studio.exe --preview | Out-Null
    if($LASTEXITCODE -ne 0){throw 'Preview failed'}
}
if($WindowCheck){
    & $compiler @flags /target:exe /main:QK.WindowCheck /out:build\WindowCheck.exe src\*.cs tests\WindowCheck.cs
    if($LASTEXITCODE -ne 0){throw 'Window test compilation failed'}
    & .\build\WindowCheck.exe
    if($LASTEXITCODE -ne 0){throw 'Window test failed'}
}
if($UsbCheck){
    & $compiler @flags /target:exe /main:QK.UsbCheck /out:build\UsbCheck.exe src\*.cs tests\UsbCheck.cs
    if($LASTEXITCODE -ne 0){throw 'USB test compilation failed'}
    & .\build\UsbCheck.exe
    if($LASTEXITCODE -ne 0){throw 'USB test failed'}
}
