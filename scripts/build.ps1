$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
$outputRoot = Join-Path $projectRoot 'build'
New-Item -ItemType Directory -Path $outputRoot -Force | Out-Null
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$sources = @(Get-ChildItem -LiteralPath (Join-Path $projectRoot 'src') -Recurse -Filter '*.cs' | ForEach-Object FullName)
$references = @('/r:System.Windows.Forms.dll', '/r:System.Drawing.dll', '/r:System.Runtime.Serialization.dll')
$wpfRoot = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\WPF'
foreach ($assembly in @('PresentationFramework.dll','PresentationCore.dll','WindowsBase.dll')) { $references += "/r:$wpfRoot\$assembly" }
$references += '/r:System.Xaml.dll'
$references += "/resource:$projectRoot\src\Desktop\Shell.xaml,Shitie.Shell.xaml"
$references += "/resource:$projectRoot\assets\logo.png,Shitie.Logo.png"
$references += "/resource:$projectRoot\assets\shitie.ico,Shitie.AppIcon.ico"
$references += "/win32icon:$projectRoot\assets\shitie.ico"
& $compiler /nologo /target:winexe /optimize+ /utf8output "/win32manifest:$projectRoot\app.manifest" /main:Shitie.Program "/out:$outputRoot\Shitie.exe" $references $sources
if ($LASTEXITCODE -ne 0) { throw '程序编译失败' }
$testSources = @(Get-ChildItem -LiteralPath (Join-Path $projectRoot 'tests') -Filter '*.cs' | ForEach-Object FullName)
& $compiler /nologo /target:exe /utf8output "/win32manifest:$projectRoot\app.manifest" /main:Shitie.IntegrationTests "/out:$outputRoot\Shitie.Tests.exe" $references $sources $testSources
if ($LASTEXITCODE -ne 0) { throw '测试编译失败' }
Write-Output "Build complete: $outputRoot\Shitie.exe"
