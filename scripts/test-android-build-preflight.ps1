# Windows-only wrapper preflight checks: never launch Unity or prompt for a signing key.
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$script = Join-Path $root 'client\Alzheimer.Client\build-android.ps1'
$tokens = $null
$parseErrors = $null
[void][System.Management.Automation.Language.Parser]::ParseFile($script, [ref]$tokens, [ref]$parseErrors)
if ($parseErrors.Count -ne 0) { throw 'PowerShell build script has parse errors.' }

function Expect-Rejection([string]$Expected, [hashtable]$Parameters) {
    try { & $script @Parameters } catch {
        if ($_.Exception.Message -like "*$Expected*") { return }
        throw "Expected '$Expected', got '$($_.Exception.Message)'"
    }
    throw "Expected preflight rejection: $Expected"
}

$oldCi = $env:CI
$oldActions = $env:GITHUB_ACTIONS
$fixtureDir = Join-Path ([IO.Path]::GetTempPath()) ('alzheimer-preflight-' + [Guid]::NewGuid().ToString('N'))
$inside = Join-Path $root ('builds\preflight-' + [Guid]::NewGuid().ToString('N'))
try {
    New-Item -ItemType Directory -Path $fixtureDir,$inside -Force | Out-Null
    $key = Join-Path $fixtureDir 'not-a-real-keystore.jks'
    $cert = Join-Path $fixtureDir 'not-a-real-certificate.pem'
    $insideKey = Join-Path $inside 'not-a-real-keystore.jks'
    # Plain text sentinels, never parsed as credentials.
    foreach ($path in @($key,$cert,$insideKey)) { Set-Content -LiteralPath $path 'fixture only' }
    $missingUnity = Join-Path $fixtureDir 'missing-unity.exe'
    $env:CI = 'true'
    $env:GITHUB_ACTIONS = 'true'
    Expect-Rejection 'trusted local workstation' @{ BuildMode='Play'; VersionCode=10 }
    $env:CI = 'false'
    $env:GITHUB_ACTIONS = 'false'
    Expect-Rejection 'explicit -VersionCode' @{ BuildMode='Play' }
    Expect-Rejection 'explicit -VersionCode' @{ BuildMode='Play'; VersionCode=9 }
    Expect-Rejection 'requires -KeystorePath' @{ BuildMode='Play'; VersionCode=10 }
    Expect-Rejection 'requires -UploadCertificatePath' @{ BuildMode='Play'; VersionCode=10; KeystorePath=$key }
    Expect-Rejection 'outside this checkout' @{ BuildMode='Play'; VersionCode=10; KeystorePath=$insideKey; UploadCertificatePath=$cert }
    Expect-Rejection 'non-debug upload key alias' @{ BuildMode='Play'; VersionCode=10; KeyAlias='androiddebugkey' }
    Expect-Rejection 'only supported in Play mode' @{ BuildMode='Release'; VersionCode=10 }
    Expect-Rejection 'require HTTPS' @{ BuildMode='Release'; ServerUrl='http://localhost:5050' }
    Expect-Rejection 'require HTTPS' @{ BuildMode='Play'; ServerUrl='http://localhost:5050' }
    Expect-Rejection 'Editor not found' @{ BuildMode='Development'; ServerUrl='http://localhost:5050'; UnityExe=$missingUnity }
    Expect-Rejection 'Editor not found' @{ BuildMode='Release'; UnityExe=$missingUnity }
    Expect-Rejection 'Editor not found' @{ BuildMode='Play'; VersionCode=10; KeystorePath=$key; UploadCertificatePath=$cert; UnityExe=$missingUnity }
} finally {
    $env:CI = $oldCi
    $env:GITHUB_ACTIONS = $oldActions
    foreach ($path in @($fixtureDir,$inside)) {
        if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path -Recurse -Force }
    }
}
Write-Host 'Android wrapper: 13 preflight checks and PowerShell parsing passed.'
