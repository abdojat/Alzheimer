param(
    [Parameter(Mandatory)][string]$UnityExe,
    [string]$TestServerUrl,
    [ValidatePattern('^[a-zA-Z0-9-]+$')][string]$ValidationName = 'stability'
)
$ErrorActionPreference = 'Stop'
$project = Split-Path -Parent $MyInvocation.MyCommand.Path
$repository = Resolve-Path (Join-Path $project '../..')
$directory = Join-Path $repository 'builds/validation'
New-Item -ItemType Directory -Path $directory -Force | Out-Null
$results = Join-Path $directory ($ValidationName + '.xml')
$log = Join-Path $directory ($ValidationName + '-tests.log')
$arguments = @('-batchmode', '-nographics', '-projectPath', ('"' + $project + '"'), '-runTests', '-testPlatform', 'PlayMode', '-testResults', ('"' + $results + '"'), '-logFile', ('"' + $log + '"'))
if ($TestServerUrl) {
    $uri = $null
    if ($TestServerUrl -match '\s' -or ![Uri]::TryCreate($TestServerUrl, [UriKind]::Absolute, [ref]$uri) -or $uri.Scheme -notin @('http', 'https')) { throw 'TestServerUrl must be HTTP(S).' }
    $arguments += @('-testServerUrl', $TestServerUrl)
}
$started = [DateTime]::UtcNow
$process = Start-Process -FilePath $UnityExe -ArgumentList $arguments -WindowStyle Hidden -PassThru -Wait
if ($process.ExitCode -ne 0 -or !(Test-Path -LiteralPath $results) -or (Get-Item -LiteralPath $results).LastWriteTimeUtc -lt $started) {
    throw "Unity did not produce fresh successful test results. See $log"
}
[xml]$report = Get-Content -LiteralPath $results
$run = $report.'test-run'
if ([int]$run.failed -ne 0 -or [int]$run.passed -eq 0) { throw "Unity tests failed or no tests ran. See $results" }
Write-Host "Unity: $($run.passed) passed, $($run.failed) failed, $($run.skipped) skipped. Results: $results"
