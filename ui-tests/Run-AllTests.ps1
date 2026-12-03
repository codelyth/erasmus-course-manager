[CmdletBinding()]
param(
    [string]$RepositoryRoot = "",
    [string]$Scenario = "",
    [switch]$Slow,
    [switch]$SkipCore,
    [switch]$OpenReport
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

# Resolve paths after parameter binding; do not rely on PSScriptRoot in defaults.
$testScriptPath = $PSCommandPath
if ([string]::IsNullOrWhiteSpace($testScriptPath)) {
    $testScriptPath = $MyInvocation.MyCommand.Path
}
if ([string]::IsNullOrWhiteSpace($testScriptPath)) {
    throw "Cannot determine the script location. Run this saved file using powershell -File."
}
$testScriptDirectory = [IO.Path]::GetDirectoryName([IO.Path]::GetFullPath($testScriptPath))
if ([string]::IsNullOrWhiteSpace($RepositoryRoot)) {
    $RepositoryRoot = [IO.Path]::GetFullPath([IO.Path]::Combine($testScriptDirectory, ".."))
}

if ([Environment]::OSVersion.Platform -ne [PlatformID]::Win32NT) {
    throw "The form tests require an interactive Windows desktop. CoreChecks can run separately on other systems."
}
$repo = [IO.Path]::GetFullPath($RepositoryRoot)
$appSource = Join-Path $repo "ErasmusCourseManager.WinForms"
$appProject = Join-Path $appSource "ErasmusCourseManager.WinForms.csproj"
$uiProject = Join-Path $testScriptDirectory "UiChecks.csproj"
$coreProject = Join-Path $repo "verification\CoreChecks.csproj"
if (-not (Test-Path -LiteralPath $appProject)) {
    throw "Application project not found: $appProject. Put ui-tests beside ErasmusCourseManager.WinForms."
}
$script:DotnetPath = (Get-Command dotnet -ErrorAction Stop).Source
$runId = (Get-Date -Format "yyyyMMdd-HHmmss") + "-" + ([guid]::NewGuid().ToString("N").Substring(0, 8))
$output = Join-Path $repo ("test-results\ui-" + $runId)
New-Item -ItemType Directory -Path $output -Force | Out-Null

function Invoke-Dotnet {
    param([string[]]$Arguments, [string]$LogPath)
    $before = $ErrorActionPreference
    try {
        # stderr is logged, while the actual exit code determines failure.
        $ErrorActionPreference = "Continue"
        & $script:DotnetPath @Arguments 2>&1 |
            Tee-Object -FilePath $LogPath |
            ForEach-Object { Write-Host $_ }
        return [int]$LASTEXITCODE
    }
    finally { $ErrorActionPreference = $before }
}

$exit = 2
$coreStatus = "NOT_RUN"
$uiStatus = "NOT_RUN"
$coreCount = 0
$runnerError = ""
$uiReport = Join-Path $output "ui-report.html"
$combinedReport = Join-Path $output "report.html"
Write-Host "Results and isolated test data: $output" -ForegroundColor Cyan
Write-Host "The tests use generated accounts, never the application's normal data folder."
Write-Host "Leave the test windows open and avoid interacting until the run finishes."

try {
    $code = Invoke-Dotnet -Arguments @("build", $appProject, "--configuration", "Debug", "-m:1", "-v:minimal") `
        -LogPath (Join-Path $output "application-build.log")
    if ($code -ne 0) { throw "Application build failed; see application-build.log." }

    if ($SkipCore) { $coreStatus = "SKIPPED" }
    else {
        if (-not (Test-Path -LiteralPath $coreProject)) { throw "Missing verification/CoreChecks.csproj. Extract the complete test package." }
        $coreLog = Join-Path $output "core-checks.log"
        $code = Invoke-Dotnet -Arguments @("run", "--project", $coreProject, "--configuration", "Debug") -LogPath $coreLog
        $coreStatus = if ($code -eq 0) { "PASS" } else { "FAIL" }
        $match = [regex]::Match((Get-Content -LiteralPath $coreLog -Raw), '(\d+) checks passed')
        if ($match.Success) { $coreCount = [int]$match.Groups[1].Value }
    }

    $code = Invoke-Dotnet -Arguments @("build", $uiProject, "--configuration", "Debug", "-m:1", "-v:minimal", "-p:AppSource=$appSource") `
        -LogPath (Join-Path $output "ui-build.log")
    if ($code -ne 0) { throw "UI test project build failed; see ui-build.log." }
    $uiDll = Join-Path $testScriptDirectory "bin\Debug\net10.0-windows\UiChecks.dll"
    $runArgs = @($uiDll, "--output", $output, "--source", $appSource)
    if ($Slow) { $runArgs += "--slow" }
    if (-not [string]::IsNullOrWhiteSpace($Scenario)) { $runArgs += @("--scenario", $Scenario) }
    $code = Invoke-Dotnet -Arguments $runArgs -LogPath (Join-Path $output "ui-console.log")
    $reportJson = Join-Path $output "ui-report.json"
    if (-not (Test-Path -LiteralPath $reportJson)) { throw "UI runner did not produce its report. Inspect ui-console.log." }
    $report = Get-Content -LiteralPath $reportJson -Raw | ConvertFrom-Json
    $uiStatus = [string]$report.Status
    if ($code -eq 3) { $uiStatus = "TIMEOUT" }
    if ($code -eq 0 -and $uiStatus -eq "PASS" -and $coreStatus -ne "FAIL") { $exit = 0 }
    else { $exit = 1 }
}
catch {
    $runnerError = $_.Exception.ToString()
    Write-Host $runnerError -ForegroundColor Red
    $exit = 2
}
finally {
    $summary = [ordered]@{
        GeneratedAt = (Get-Date).ToString("o")
        ApplicationProject = $appProject
        CoreStatus = $coreStatus
        CoreChecksPassed = $coreCount
        UiStatus = $uiStatus
        ScenarioFilter = $Scenario
        ExitCode = $exit
        RunnerError = $runnerError
        UiReport = $uiReport
        Isolation = "Test-only AppSettings; normal LocalAppData is not used"
    }
    $summary | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $output "summary.json") -Encoding UTF8
    Write-Host ""
    Write-Host "Core: $coreStatus ($coreCount checks). UI: $uiStatus. Exit code: $exit" -ForegroundColor Cyan
    Write-Host "Report directory: $output"
    $overall = if ($exit -eq 0) { "PASS" } else { "FAIL / INCOMPLETE" }
    $coreFile = Join-Path $output "core-checks.log"
    $coreText = if (Test-Path -LiteralPath $coreFile) { Get-Content -LiteralPath $coreFile -Raw } else { "Core checks were not run." }
    $encodedCore = [Net.WebUtility]::HtmlEncode($coreText)
    $encodedError = [Net.WebUtility]::HtmlEncode($runnerError)
    $page = @"
<!doctype html><html lang="en"><meta charset="utf-8"><title>ECM Test Results</title>
<style>body{font:16px system-ui;max-width:1100px;margin:32px auto;padding:0 20px;color:#1c2738}pre{white-space:pre-wrap;background:#f0f3f8;padding:16px}iframe{width:100%;height:1000px;border:1px solid #ddd}</style>
<h1>Erasmus Course Manager: $overall</h1>
<p><b>Core:</b> $coreStatus ($coreCount passing checks). <b>UI:</b> $uiStatus. <b>Exit:</b> $exit</p>
<p>UI form integration checks use generated data. Physical mouse/keyboard, pixel-perfect layout and untested DPI configurations remain manual checks.</p>
<pre>$encodedError</pre>
<details><summary>Core Check Output</summary><pre>$encodedCore</pre></details>
<p><a href="ui-report.html">Open Full UI Report</a> | <a href="application-build.log">Application Build</a> | <a href="ui-build.log">UI Build</a> | <a href="ui-console.log">UI Console</a></p>
<iframe src="ui-report.html" title="UI scenario details"></iframe></html>
"@
    $page | Set-Content -LiteralPath $combinedReport -Encoding UTF8
    Write-Host "Combined report: $combinedReport"
    if ($OpenReport) { Start-Process -FilePath $combinedReport }
}
exit $exit
