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
$desktopProjectDir = Split-Path -Path $desktopProjectPath -Parent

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

function Remove-StaleWpfTempFiles {
    $patterns = @("*_wpftmp.csproj", "*_wpftmp.csproj.nuget.*", "*.wpftmp")
    foreach ($pattern in $patterns) {
        $files = Get-ChildItem -Path $desktopProjectDir -Filter $pattern -File -ErrorAction SilentlyContinue
        foreach ($file in $files) {
            try {
                attrib -R $file.FullName 2>$null | Out-Null
                Remove-Item -Path $file.FullName -Force -ErrorAction Stop
            }
            catch {
                Write-Host "Could not remove temp file yet: $($file.Name)" -ForegroundColor DarkYellow
            }
        }
    }
}

function Stop-BuildLocks {
    & dotnet build-server shutdown | Out-Null

    $lockingProcesses = Get-Process -Name "MSBuild", "VBCSCompiler", "dotnet", "XDesProc" -ErrorAction SilentlyContinue
    if ($lockingProcesses) {
        foreach ($proc in $lockingProcesses) {
            try {
                Stop-Process -Id $proc.Id -Force -ErrorAction Stop
            }
            catch {
            }
        }
        Start-Sleep -Milliseconds 400
    }
}

function Invoke-BuildWithRetry {
    $maxAttempts = 3
    for ($attempt = 1; $attempt -le $maxAttempts; $attempt++) {
        Stop-BuildLocks
        Remove-StaleWpfTempFiles
        Write-Host "Building solution ($Configuration)... (attempt $attempt/$maxAttempts)" -ForegroundColor Cyan

        $buildOutput = & dotnet build $solutionPath -c $Configuration -v normal --disable-build-servers -m:1 /nr:false /p:UseSharedCompilation=false 2>&1
        $buildOutput | ForEach-Object { Write-Host $_ }

        if ($LASTEXITCODE -eq 0) {
            return
        }

        $outputText = ($buildOutput | Out-String)
        $isWpfTempAccessIssue = $outputText -match "_wpftmp\.csproj" -and $outputText -match "Access to the path"
        if (-not $isWpfTempAccessIssue -or $attempt -eq $maxAttempts) {
            if ($isWpfTempAccessIssue) {
                Write-Host "WPF temp file lock persists. Close Visual Studio XAML designer windows and retry." -ForegroundColor Red
            }
            throw "Build failed."
        }

        Write-Host "Detected WPF temp-file access issue. Cleaning stale temp files and retrying..." -ForegroundColor Yellow
        Start-Sleep -Milliseconds 700
    }
}
Invoke-BuildWithRetry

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
