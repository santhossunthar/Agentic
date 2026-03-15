param(
    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Debug",
    [switch]$NoRun
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$repoRoot = $PSScriptRoot
$solutionPath = Join-Path $repoRoot "AgentMvp.slnx"
$desktopProjectPath = Join-Path $repoRoot "Agent.Desktop\Agent.Desktop.csproj"

if (-not (Test-Path $solutionPath)) {
    throw "Solution not found: $solutionPath"
}

if (-not (Test-Path $desktopProjectPath)) {
    throw "Desktop project not found: $desktopProjectPath"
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
& dotnet run --project $desktopProjectPath -c $Configuration --no-build -v minimal
exit $LASTEXITCODE
