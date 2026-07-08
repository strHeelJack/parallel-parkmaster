# Fix package conflicts and relaunch ParallelParkmaster's ParkMania (one Editor only)
$ErrorActionPreference = 'Stop'

$GameTitle = "ParallelParkmaster's ParkMania"
$ProjectRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$UnityProject = Join-Path $ProjectRoot 'Game'
$UnityVersion = '6000.5.2f1'
$UnityExe = Join-Path ${env:ProgramFiles} "Unity\Hub\Editor\$UnityVersion\Editor\Unity.exe"

Write-Host "`n  $GameTitle - Unity repair" -ForegroundColor Yellow

Get-Process Unity -ErrorAction SilentlyContinue | ForEach-Object {
    Write-Host "  Closing Unity PID $($_.Id) ..." -ForegroundColor DarkGray
    Stop-Process -Id $_.Id -Force
}
Start-Sleep -Seconds 3

# Stale compile artifacts (safe to delete; Unity rebuilds)
foreach ($rel in @(
    'Library\Bee',
    'Library\ScriptAssemblies',
    'Library\PackageCache\com.unity.collab-proxy@*',
    'Library\PackageCache\com.unity.timeline@*',
    'Library\PackageCache\com.unity.visualscripting@*'
)) {
    Get-ChildItem (Join-Path $UnityProject $rel) -ErrorAction SilentlyContinue | ForEach-Object {
        Write-Host "  Removing $($_.FullName)" -ForegroundColor DarkGray
        Remove-Item $_.FullName -Recurse -Force
    }
}

Get-ChildItem $UnityProject -Filter '*.csproj' -ErrorAction SilentlyContinue | Remove-Item -Force
Get-ChildItem $UnityProject -Filter '*.sln' -ErrorAction SilentlyContinue | Remove-Item -Force
Remove-Item (Join-Path $UnityProject 'Packages\packages-lock.json') -Force -ErrorAction SilentlyContinue

if (-not (Test-Path $UnityExe)) {
    Write-Host "  Unity $UnityVersion not found. Install via Unity Hub." -ForegroundColor Red
    exit 1
}

Write-Host "  Relaunching Editor (single instance) ..." -ForegroundColor Green
Start-Process -FilePath $UnityExe -ArgumentList '-projectPath', $UnityProject
Write-Host @"

  ONE Editor only. If Hub also opened this project, close the duplicate.
  When loaded: ParkMaster -> Build Phase 1 Scene -> Play

"@ -ForegroundColor Cyan