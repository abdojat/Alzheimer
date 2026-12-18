param(
    [string]$UnityExe,
    [switch]$Interactive,
    [ValidateSet('Development', 'Release', 'Play')][string]$BuildMode = 'Development',
    [string]$ServerUrl = 'https://alzheimer-server.onrender.com',
    [int]$VersionCode,
    [string]$KeystorePath,
    [string]$KeyAlias = 'alzheimer-upload',
    [string]$UploadCertificatePath
)

$ErrorActionPreference = "Stop"
$project = Split-Path -Parent $MyInvocation.MyCommand.Path
$requiredUnity = (Select-String -LiteralPath (Join-Path $project 'ProjectSettings/ProjectVersion.txt') -Pattern '^m_EditorVersion: (.+)$').Matches[0].Groups[1].Value.Trim()
$repository = (Resolve-Path (Join-Path $project "..\..")).Path
$isPlay = $BuildMode -eq 'Play'
$isRelease = $BuildMode -ne 'Development'
$output = Join-Path $repository $(switch ($BuildMode) {
    'Development' { 'builds\android\Alzheimer.apk' }
    'Release' { 'builds\android\Alzheimer-release.apk' }
    'Play' { 'builds\android\Alzheimer-play.aab' }
})
if ($ServerUrl -notmatch '^https?://[a-zA-Z0-9.:-]+(?:/[a-zA-Z0-9/_-]*)?$' -or
    ($isRelease -and -not $ServerUrl.StartsWith('https://'))) {
    throw 'Invalid server URL; Release and Play require HTTPS.'
}

if ($isPlay) {
    if ($env:GITHUB_ACTIONS -eq 'true' -or $env:CI -in @('true', '1')) {
        throw 'Play signing is restricted to a trusted local workstation.'
    }
    if ($VersionCode -lt 10 -or $VersionCode -gt 2100000000) {
        throw 'Play requires an explicit -VersionCode between 10 and 2100000000.'
    }
    if ([string]::IsNullOrWhiteSpace($KeyAlias) -or $KeyAlias -eq 'androiddebugkey') {
        throw 'Play requires a non-debug upload key alias.'
    }
    if (-not $KeystorePath -or -not (Test-Path -LiteralPath $KeystorePath -PathType Leaf)) {
        throw 'Play requires -KeystorePath pointing to an existing private upload keystore.'
    }
    if (-not $UploadCertificatePath -or -not (Test-Path -LiteralPath $UploadCertificatePath -PathType Leaf)) {
        throw 'Play requires -UploadCertificatePath pointing to the matching public upload certificate.'
    }
    $KeystorePath = (Resolve-Path -LiteralPath $KeystorePath).Path
    $UploadCertificatePath = (Resolve-Path -LiteralPath $UploadCertificatePath).Path
    $expectedCertificateHash = (Get-FileHash -LiteralPath $UploadCertificatePath -Algorithm SHA256).Hash
    $repoPrefix = $repository.TrimEnd([char[]]"\/") + [IO.Path]::DirectorySeparatorChar
    if ($KeystorePath.StartsWith($repoPrefix, [StringComparison]::OrdinalIgnoreCase)) {
        throw 'The private upload keystore must be outside this checkout.'
    }
} elseif ($PSBoundParameters.ContainsKey('VersionCode') -or
          $PSBoundParameters.ContainsKey('KeystorePath') -or
          $PSBoundParameters.ContainsKey('UploadCertificatePath') -or
          $PSBoundParameters.ContainsKey('KeyAlias')) {
    throw 'Signing inputs and -VersionCode are only supported in Play mode.'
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

$UnityExe = (Resolve-Path -LiteralPath $UnityExe).Path
New-Item -ItemType Directory -Path (Split-Path -Parent $output) -Force | Out-Null
$buildOutput = $output
if ($isPlay) {
    $java = Join-Path (Split-Path -Parent $UnityExe) 'Data\PlaybackEngines\AndroidPlayer\OpenJDK\bin\java.exe'
    $verifier = Join-Path $repository 'scripts\VerifyPlayBundle.java'
    if (-not (Test-Path -LiteralPath $java -PathType Leaf) -or
        -not (Test-Path -LiteralPath $verifier -PathType Leaf)) {
        throw 'Unity Android OpenJDK and the bundle verifier are required.'
    }
    # Keep raw logs and any unverified bundle out of the public output folder.
    $privateDir = Join-Path $repository ("builds\private\play-" + $VersionCode + "-" + [Guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $privateDir -Force | Out-Null
    $log = Join-Path $privateDir 'unity.log'
    $buildOutput = Join-Path $privateDir 'Alzheimer-play.aab'
} else {
    $log = Join-Path $project "build-android-$BuildMode.log"
    if (Test-Path -LiteralPath $log) { Remove-Item -LiteralPath $log -Force }
}

function Set-ChildSecret {
    param([Diagnostics.ProcessStartInfo]$StartInfo, [string]$Name, [Security.SecureString]$Secret)
    $ptr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($Secret)
    try {
        $StartInfo.EnvironmentVariables[$Name] = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($ptr)
    } finally {
        [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($ptr)
    }
}

$unityArguments = @()
$buildCommit = 'unknown'
if (Get-Command git -ErrorAction SilentlyContinue) {
    $revision = & git -C $repository rev-parse HEAD
    if ($LASTEXITCODE -eq 0 -and $revision -match '^[a-fA-F0-9]{40}$') {
        $buildCommit = $revision.Trim()
        if (@(& git -C $repository status --porcelain).Count -gt 0) { $buildCommit += '-dirty' }
    }
}
if ($isPlay -and ($buildCommit -eq 'unknown' -or $buildCommit.EndsWith('-dirty'))) {
    throw 'Build Play from a clean Git checkout of the reviewed release commit.'
}
if (-not $Interactive) {
    $unityArguments += @("-batchmode", "-nographics")
}
$unityArguments += @(
    "-quit",
    "-projectPath", ('"' + $project + '"'),
    "-executeMethod", "Alzheimer.Client.Editor.BuildAndroid.Build",
    "-output", ('"' + $buildOutput + '"'),
    "-buildMode", $BuildMode,
    "-serverUrl", $ServerUrl,
    "-buildCommit", $buildCommit,
    "-logFile", ('"' + $log + '"')
)
if ($isPlay) {
    $unityArguments += @('-playVersionCode', $VersionCode.ToString([Globalization.CultureInfo]::InvariantCulture))
}

# Reject an artifact if runtime/editor C# changed while Unity was building it.
$sourceRoots = @((Join-Path $project 'Assets/Scripts'), (Join-Path $project 'Assets/Editor'))
$sourceHashes = @{}
foreach ($sourceFile in Get-ChildItem -LiteralPath $sourceRoots -Filter '*.cs' -File -Recurse) {
    $sourceHashes[$sourceFile.FullName] = (Get-FileHash -LiteralPath $sourceFile.FullName -Algorithm SHA256).Hash
}

try {
    if ($isPlay) {
        $startInfo = New-Object Diagnostics.ProcessStartInfo
        $startInfo.FileName = $UnityExe
        $startInfo.Arguments = ($unityArguments -join ' ')
        $startInfo.UseShellExecute = $false
        $startInfo.WindowStyle = [Diagnostics.ProcessWindowStyle]::Hidden
        $storePass = $null
        $keyPass = $null
        try {
            # No secret is written to the parent environment or command line.
            $storePass = Read-Host 'Upload keystore password' -AsSecureString
            $keyPass = Read-Host 'Upload key password' -AsSecureString
            if ($storePass.Length -eq 0 -or $keyPass.Length -eq 0) { throw 'Signing passwords cannot be empty.' }
            $startInfo.EnvironmentVariables['ALZHEIMER_KEYSTORE_PATH'] = $KeystorePath
            $startInfo.EnvironmentVariables['ALZHEIMER_KEY_ALIAS'] = $KeyAlias
            Set-ChildSecret $startInfo 'ALZHEIMER_KEYSTORE_PASSWORD' $storePass
            Set-ChildSecret $startInfo 'ALZHEIMER_KEY_PASSWORD' $keyPass
            $buildStartedUtc = [DateTime]::UtcNow
            $unityProcess = [Diagnostics.Process]::Start($startInfo)
        } finally {
            if ($storePass) { $storePass.Dispose() }
            if ($keyPass) { $keyPass.Dispose() }
            foreach ($name in @('ALZHEIMER_KEYSTORE_PATH', 'ALZHEIMER_KEY_ALIAS', 'ALZHEIMER_KEYSTORE_PASSWORD', 'ALZHEIMER_KEY_PASSWORD')) {
                $startInfo.EnvironmentVariables.Remove($name)
            }
        }
        try {
            $unityProcess.WaitForExit()
            $exitCode = $unityProcess.ExitCode
        } finally {
            $unityProcess.Dispose()
        }
    } else {
        $buildStartedUtc = [DateTime]::UtcNow
        $unityProcess = Start-Process -FilePath $UnityExe -ArgumentList $unityArguments -PassThru -Wait -WindowStyle Hidden
        $exitCode = $unityProcess.ExitCode
    }
    if ($exitCode -ne 0) {
        throw "Unity build failed. See local log: $log"
    }
    $finalSources = @(Get-ChildItem -LiteralPath $sourceRoots -Filter '*.cs' -File -Recurse)
    if ($finalSources.Count -ne $sourceHashes.Count) { throw 'Source files changed during the build. Rebuild the Android artifact.' }
    foreach ($sourceFile in $finalSources) {
        if ($sourceHashes[$sourceFile.FullName] -ne (Get-FileHash -LiteralPath $sourceFile.FullName -Algorithm SHA256).Hash) {
            throw "Source changed during the build: $($sourceFile.FullName). Rebuild the Android artifact."
        }
    }
    if (-not (Test-Path -LiteralPath $buildOutput -PathType Leaf)) {
        throw "Unity completed without creating $buildOutput"
    }
    $freshArtifact = Get-Item -LiteralPath $buildOutput
    if ($freshArtifact.LastWriteTimeUtc -lt $buildStartedUtc -or
        -not (Select-String -LiteralPath $log -Pattern "ALZHEIMER_ANDROID_BUILD_SUCCEEDED: $buildOutput" -SimpleMatch -Quiet)) {
        throw "Unity did not confirm a fresh successful player build. See local log: $log"
    }
    if ($isPlay) {
        if ((Get-FileHash -LiteralPath $UploadCertificatePath -Algorithm SHA256).Hash -ne $expectedCertificateHash) {
            throw 'The expected upload certificate changed during the build.'
        }
        # Verify every content entry, exactly one expected non-debug signer, and bundle structure.
        & $java $verifier $buildOutput $UploadCertificatePath
        if ($LASTEXITCODE -ne 0) { throw 'Play AAB signature verification failed; no new public output was promoted.' }
        Move-Item -LiteralPath $buildOutput -Destination $output -Force
    }

    $artifactHash = Get-FileHash -LiteralPath $output -Algorithm SHA256
    [System.IO.File]::WriteAllText($output + '.sha256', $artifactHash.Hash + '  ' + [System.IO.Path]::GetFileName($output) + [Environment]::NewLine)
    Write-Host "Android artifact created: $output"
    $artifactHash | Format-List
} finally {
    # Never leave an unverified Play bundle at the public output path.
    if ($isPlay -and (Test-Path -LiteralPath $buildOutput)) {
        Remove-Item -LiteralPath $buildOutput -Force
    }
}
