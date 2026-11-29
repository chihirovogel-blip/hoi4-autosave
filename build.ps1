$ErrorActionPreference = 'Stop'

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $scriptDir

$fw = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
$csc = Join-Path $fw 'csc.exe'
if (-not (Test-Path $csc)) {
    throw "未找到 C# 编译器: $csc"
}

$wpf = Join-Path $fw 'WPF'
$outExe = Join-Path $scriptDir 'HOI4AutoSave.exe'

$argsList = @(
    '/nologo',
    '/target:winexe',
    '/optimize+',
    '/platform:anycpu',
    '/codepage:65001',
    '/utf8output',
    '/warnaserror-',
    "/win32manifest:$(Join-Path $scriptDir 'app.manifest')",
    "/out:$outExe",
    "/r:$fw\System.dll",
    "/r:$fw\System.Core.dll",
    "/r:$fw\System.Xml.dll",
    "/r:$fw\System.Xaml.dll",
    "/r:$wpf\WindowsBase.dll",
    "/r:$wpf\PresentationCore.dll",
    "/r:$wpf\PresentationFramework.dll",
    (Join-Path $scriptDir 'Program.cs')
)

Write-Host "正在编译 HOI4AutoSave.exe ..."
& $csc @argsList
if ($LASTEXITCODE -ne 0) {
    throw "编译失败，退出码: $LASTEXITCODE"
}

$fi = Get-Item $outExe
Write-Host ("编译成功: {0} ({1:N0} 字节)" -f $fi.FullName, $fi.Length)
