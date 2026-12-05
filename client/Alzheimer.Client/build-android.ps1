param(
    [string]$UnityExe,
    [switch]$Interactive,
    [ValidateSet('Development', 'Release')][string]$BuildMode = 'Development',
    [string]$ServerUrl = 'https://alzheimer-server.onrender.com'
)

$ErrorActionPreference = "Stop"
$project = Split-Path -Parent $MyInvocation.MyCommand.Path
$requiredUnity = (Select-String -LiteralPath (Join-Path $project 'ProjectSettings/ProjectVersion.txt') -Pattern '^m_EditorVersion: (.+)$').Matches[0].Groups[1].Value.Trim()
$repository = Resolve-Path (Join-Path $project "..\..")
$output = Join-Path $repository $(if ($BuildMode -eq 'Release') { 'builds\android\Alzheimer-release.apk' } else { 'builds\android\Alzheimer.apk' })
if ($ServerUrl -notmatch '^https?://[a-zA-Z0-9.:-]+(?:/[a-zA-Z0-9/_-]*)?$' -or
    ($BuildMode -eq 'Release' -and -not $ServerUrl.StartsWith('https://'))) {
    throw 'Invalid server URL; release requires HTTPS.'
}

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
                Where-Object { $_.Directory.Parent.Name -eq $requiredUnity } |
                Select-Object -First 1
            if ($match) { $UnityExe = $match.FullName }
        }
    }
}

if (-not $UnityExe -or -not (Test-Path $UnityExe)) {
    throw "Unity $requiredUnity Editor not found. Pass -UnityExe 'C:\...\Unity.exe'."
}

New-Item -ItemType Directory -Path (Split-Path -Parent $output) -Force | Out-Null
$log = Join-Path $project "build-android-$BuildMode.log"

$unityArguments = @()
$buildCommit = 'unknown'
if (Get-Command git -ErrorAction SilentlyContinue) {
    $revision = & git -C $repository rev-parse HEAD
    if ($LASTEXITCODE -eq 0 -and $revision -match '^[a-fA-F0-9]{40}$') {
        $buildCommit = $revision.Trim()
        if (@(& git -C $repository status --porcelain).Count -gt 0) { $buildCommit += '-dirty' }
    }
}
if (-not $Interactive) {
    $unityArguments += @("-batchmode", "-nographics")
}
$unityArguments += @(
    "-quit",
    "-projectPath", ('"' + $project + '"'),
    "-executeMethod", "Alzheimer.Client.Editor.BuildAndroid.Build",
    "-output", ('"' + $output + '"'),
    "-buildMode", $BuildMode,
    "-serverUrl", $ServerUrl,
    "-buildCommit", $buildCommit,
    "-logFile", ('"' + $log + '"')
)
$buildStartedUtc = [DateTime]::UtcNow
# Reject an APK if runtime/editor C# changed after Unity began compiling it.
$sourceRoots = @((Join-Path $project 'Assets/Scripts'), (Join-Path $project 'Assets/Editor'))
$sourceHashes = @{}
foreach ($sourceFile in Get-ChildItem -LiteralPath $sourceRoots -Filter '*.cs' -File -Recurse) {
    $sourceHashes[$sourceFile.FullName] = (Get-FileHash -LiteralPath $sourceFile.FullName -Algorithm SHA256).Hash
}
$unityProcess = Start-Process `
    -FilePath $UnityExe `
    -ArgumentList $unityArguments `
    -PassThru `
    -Wait `
    -WindowStyle Hidden

if ($unityProcess.ExitCode -ne 0) {
    throw "Unity build failed. See $log"
}
$finalSources = @(Get-ChildItem -LiteralPath $sourceRoots -Filter '*.cs' -File -Recurse)
if ($finalSources.Count -ne $sourceHashes.Count) { throw 'Source files changed during the build. Rebuild the APK.' }
foreach ($sourceFile in $finalSources) {
    if ($sourceHashes[$sourceFile.FullName] -ne (Get-FileHash -LiteralPath $sourceFile.FullName -Algorithm SHA256).Hash) {
        throw "Source changed during the build: $($sourceFile.FullName). Rebuild the APK."
    }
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
$apkHash = Get-FileHash -LiteralPath $output -Algorithm SHA256
[System.IO.File]::WriteAllText($output + '.sha256', $apkHash.Hash + '  ' + [System.IO.Path]::GetFileName($output) + "`n")
$apkHash | Format-List
