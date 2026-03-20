param(
    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Debug",
    [switch]$NoRun,
    [switch]$KeepRunningProcess
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$repoRoot = $PSScriptRoot
$solutionPath = Join-Path $repoRoot "AgentMvp.slnx"
$desktopProjectPath = Join-Path $repoRoot "Agent.Desktop\Agent.Desktop.csproj"
$desktopExePath = Join-Path $repoRoot ".artifacts\bin\Agent.Desktop\$Configuration\net10.0-windows\Agent.Desktop.exe"

if (-not (Test-Path $solutionPath)) {
    throw "Solution not found: $solutionPath"
}

if (-not (Test-Path $desktopProjectPath)) {
    throw "Desktop project not found: $desktopProjectPath"
}

if (-not $KeepRunningProcess) {
    $runningDesktop = Get-Process -Name "Agent.Desktop" -ErrorAction SilentlyContinue
    if ($runningDesktop) {
        Write-Host "Stopping existing Agent.Desktop process..." -ForegroundColor Yellow
        $runningDesktop | Stop-Process -Force
        Start-Sleep -Milliseconds 300
    }
}

Write-Host "Building solution ($Configuration)..." -ForegroundColor Cyan
& dotnet build $solutionPath -c $Configuration -v minimal
if ($LASTEXITCODE -ne 0) {
    throw "Build failed."
}

if ($NoRun) {
    Write-Host "Build completed. Skipping run because -NoRun was specified." -ForegroundColor Yellow
    exit 0
}

Write-Host "Running desktop app..." -ForegroundColor Green
if (-not (Test-Path $desktopExePath)) {
    throw "Desktop executable not found: $desktopExePath"
}

$process = Start-Process -FilePath $desktopExePath -PassThru
Start-Sleep -Milliseconds 1200

if ($process.HasExited) {
    throw "Desktop app exited immediately (exit code: $($process.ExitCode)). Check Windows Event Viewer Application log for '.NET Runtime' details."
}

Write-Host "Desktop app started (PID: $($process.Id))." -ForegroundColor Green
exit 0
