param(
    [string]$UnityExe,
    [switch]$Interactive
)

$ErrorActionPreference = "Stop"
$project = Split-Path -Parent $MyInvocation.MyCommand.Path
$repository = Resolve-Path (Join-Path $project "..\..")
$output = Join-Path $repository "builds\android\Alzheimer.apk"

if (-not $UnityExe) {
    $candidates = @(
        "${env:ProgramFiles}\Unity\Hub\Editor",
        "${env:ProgramFiles(x86)}\Unity\Hub\Editor",
        "${env:LOCALAPPDATA}\UnityHub\Editor",
        "D:\Unity\Hub\Editor"
    )
    foreach ($candidate in $candidates) {
        if (Test-Path $candidate) {
            $match = Get-ChildItem $candidate -Filter Unity.exe -Recurse -ErrorAction SilentlyContinue |
                Where-Object { $_.FullName -match "6000\." } |
                Select-Object -First 1
            if ($match) { $UnityExe = $match.FullName }
        }
    }
}

if (-not $UnityExe -or -not (Test-Path $UnityExe)) {
    throw "Unity 6000.6.10f1 Editor not found. Pass -UnityExe 'C:\...\Unity.exe'."
}

New-Item -ItemType Directory -Path (Split-Path -Parent $output) -Force | Out-Null
$log = Join-Path $project "build-android.log"

$unityArguments = @()
if (-not $Interactive) {
    $unityArguments += @("-batchmode", "-nographics")
}
$unityArguments += @(
    "-quit",
    "-projectPath", $project,
    "-executeMethod", "Alzheimer.Client.Editor.BuildAndroid.Build",
    "-output", $output,
    "-logFile", $log
)
$buildStartedUtc = [DateTime]::UtcNow
$unityProcess = Start-Process `
    -FilePath $UnityExe `
    -ArgumentList $unityArguments `
    -PassThru `
    -Wait `
    -WindowStyle Hidden

if ($unityProcess.ExitCode -ne 0) {
    throw "Unity build failed. See $log"
}
if (-not (Test-Path $output)) {
    throw "Unity completed without creating $output"
}

$freshApk = Get-Item -LiteralPath $output
if ($freshApk.LastWriteTimeUtc -lt $buildStartedUtc -or
    -not (Select-String -LiteralPath $log -Pattern 'ALZHEIMER_ANDROID_BUILD_SUCCEEDED:' -SimpleMatch -Quiet)) {
    throw "Unity did not confirm a fresh successful player build. An older APK may still exist. See $log"
}
Write-Host "APK created: $output"
