# ParallelParkmaster's ParkMania — Unity startup
# Canonical: Desktop\Projects\ExpertParkmaster\Start-ExpertParkmaster.ps1

$ErrorActionPreference = 'Stop'

$GameTitle = "ParallelParkmaster's ParkMania"
$ProjectRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$UnityProject = Join-Path $ProjectRoot 'Game'
$UnityVersion = '6000.5.2f1'
$UnityExe = Join-Path ${env:ProgramFiles} "Unity\Hub\Editor\$UnityVersion\Editor\Unity.exe"
$HubExe = Join-Path ${env:ProgramFiles} 'Unity Hub\Unity Hub.exe'

function Show-Notice([string]$Message) {
    Write-Host ''
    Write-Host $Message -ForegroundColor Yellow
    Write-Host ''
    try {
        Add-Type -AssemblyName System.Windows.Forms
        [void][System.Windows.Forms.MessageBox]::Show(
            $Message,
            $GameTitle,
            [System.Windows.Forms.MessageBoxButtons]::OK
        )
    }
    catch {
        # Headless — console only
    }
}

Write-Host ''
Write-Host "  $GameTitle" -ForegroundColor Yellow
Write-Host "  Unity project: $UnityProject" -ForegroundColor DarkGray
Write-Host ''

if (-not (Test-Path $UnityProject)) {
    Show-Notice "Unity project folder not found:`n$UnityProject"
    exit 1
}

Set-Clipboard -Value $UnityProject
Write-Host '  Project path copied to clipboard (Hub Import).' -ForegroundColor DarkGray

$settingsAsset = Join-Path $UnityProject 'ProjectSettings\ProjectSettings.asset'
if (-not (Test-Path $settingsAsset)) {
    Show-Notice @"
FIRST OPEN - use Unity Hub once:

1. Add > Add project from disk (or Import project)
2. Paste from clipboard (Ctrl+V)
3. Select the Game folder
4. Open with Unity 6.5 ($UnityVersion)

After first import, this launcher opens the Editor directly.
"@
}

if (Test-Path $UnityExe) {
    Write-Host "  Launching Unity Editor $UnityVersion ..." -ForegroundColor Green
    Start-Process -FilePath $UnityExe -ArgumentList '-projectPath', $UnityProject
    exit 0
}

if (Test-Path $HubExe) {
    Write-Host '  Unity Editor not found - opening Hub.' -ForegroundColor Yellow
    Start-Process -FilePath $HubExe
    $hubMsg = "Unity Editor $UnityVersion not installed.`n`nHub - Installs - add 6000.5.2f1, then Import project and paste path from clipboard."
    Show-Notice $hubMsg
    exit 0
}

Show-Notice 'Unity Hub and Editor not found. Install Unity 6.5 via unity.com / Unity Hub.'
exit 1