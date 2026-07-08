# Creates / refreshes Desktop shortcut for ParallelParkmaster's ParkMania
$ErrorActionPreference = 'Stop'

$GameTitle = "ParallelParkmaster's ParkMania"
$ProjectRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$LauncherBat = Join-Path $ProjectRoot 'Start-ExpertParkmaster.bat'
$HubFolder = Join-Path ([Environment]::GetFolderPath('Desktop')) 'ExpertParkMaster'
$DesktopLnk = Join-Path $HubFolder "$GameTitle.lnk"
$OldLnk = Join-Path ([Environment]::GetFolderPath('Desktop')) 'ParallelParkMaster Mania.lnk'
$OldRootLnk = Join-Path ([Environment]::GetFolderPath('Desktop')) "$GameTitle.lnk"

if (-not (Test-Path $HubFolder)) {
    New-Item -ItemType Directory -Path $HubFolder -Force | Out-Null
}

if (-not (Test-Path $LauncherBat)) {
    Write-Error "Launcher not found: $LauncherBat"
}

foreach ($stale in @($OldLnk, $OldRootLnk)) {
    if (Test-Path $stale) {
        Remove-Item $stale -Force
    }
}

$wsh = New-Object -ComObject WScript.Shell
$shortcut = $wsh.CreateShortcut($DesktopLnk)
$shortcut.TargetPath = $LauncherBat
$shortcut.WorkingDirectory = $ProjectRoot
$shortcut.WindowStyle = 1
$shortcut.Description = "Launch Unity 6 project for $GameTitle"
$shortcut.Save()

Write-Host "Shortcut created: $DesktopLnk" -ForegroundColor Green