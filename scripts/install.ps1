$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
$sourceExe = Join-Path $projectRoot 'Shitie.exe'
if (-not (Test-Path -LiteralPath $sourceExe)) { $sourceExe = Join-Path $projectRoot 'build\Shitie.exe' }
if (-not (Test-Path -LiteralPath $sourceExe)) { throw 'Build first: ./scripts/build.ps1' }
if (Get-Process -Name Shitie -ErrorAction SilentlyContinue) { throw 'Exit Shitie from its tray menu before upgrading.' }
$installRoot = Join-Path $env:LOCALAPPDATA 'Programs\Shitie'
New-Item -ItemType Directory -Path $installRoot -Force | Out-Null
$targetExe = Join-Path $installRoot 'Shitie.exe'
if ([IO.Path]::GetFullPath($sourceExe) -ne [IO.Path]::GetFullPath($targetExe)) { Copy-Item -LiteralPath $sourceExe -Destination $targetExe -Force }
$shell = New-Object -ComObject WScript.Shell
foreach ($folder in @([Environment]::GetFolderPath('Desktop'), [Environment]::GetFolderPath('Programs'))) {
    $shortcut = $shell.CreateShortcut((Join-Path $folder 'Shitie.lnk'))
    $shortcut.TargetPath = $targetExe
    $shortcut.IconLocation = "$targetExe,0"
    $shortcut.WorkingDirectory = $installRoot
    $shortcut.Save()
}
Write-Output "Installed: $targetExe"
Start-Process -FilePath $targetExe
