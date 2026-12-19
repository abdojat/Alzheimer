# Google Play release engineering — Alzheimer v1.6.2

This milestone prepares an internal-test artifact, not a public release. The
stable v1.6.2 source tag, uploaded GitHub APK and existing gameplay/networking
remain unchanged. Do all signing on a trusted Windows PC with the licensed
Unity 6000.6.10f1 Android module (SDK/NDK/OpenJDK). Install SDK platform 36.

| Mode | Output under builds/android | Package | Version | Signing |
| --- | --- | --- | --- | --- |
| Development | Alzheimer.apk | com.yourstudio.alzheimer | 1.6.2 / 9 | debug |
| Release | Alzheimer-release.apk | com.yourstudio.alzheimer | 1.6.2 / 9 | debug (non-development build) |
| Play | Alzheimer-play.aab | com.abdojat.alzheimer | 1.6.2 / 10 initially | private upload key |

The Play identifier is reserved in code, not verified or registered in Play
Console. Verify availability before creating the app: package names are
permanent. Legacy APK and Play installs coexist and do not share app-scoped
preferences or reconnect credentials. Reuse the identifier and upload key
for all future Play releases. Increase the code for every new upload (do
not rebuild merely to promote the same AAB between tracks).

## 1. Create an upload key privately (first time only)

Use a local PowerShell window, **not an AI terminal, remote runner, chat or
shared/screen-recorded session**. Keep the key and backups outside every
checkout, including linked/junction paths. Use a user-only access-controlled
directory and encrypt the backup. Never share the keystore, passwords, private
logs or generated Unity/Gradle intermediates. Keep the public certificate
separately. Do not regenerate the key on subsequent updates.

~~~powershell
$unityEditor = 'C:\Program Files\Unity\Hub\Editor\6000.6.10f1\Editor'
$jdk = Join-Path $unityEditor 'Data\PlaybackEngines\AndroidPlayer\OpenJDK'
$keyDir = Join-Path $env:USERPROFILE 'AlzheimerSigning'
New-Item -ItemType Directory -Path $keyDir -Force | Out-Null
$key = Join-Path $keyDir 'alzheimer-upload.jks'
$cert = Join-Path $keyDir 'alzheimer-upload-cert.pem'
if (Test-Path -LiteralPath $key) { throw 'Upload key already exists; do not overwrite or regenerate it.' }
& "$jdk\bin\keytool.exe" -genkeypair -v -keystore $key -storetype JKS -alias alzheimer-upload -keyalg RSA -keysize 3072 -validity 10000
if ($LASTEXITCODE -ne 0) { throw 'Key generation did not complete.' }
& "$jdk\bin\keytool.exe" -exportcert -rfc -keystore $key -alias alzheimer-upload -file $cert
if ($LASTEXITCODE -ne 0) { throw 'Public certificate export did not complete.' }
~~~

Choose strong unique passwords when keytool prompts. Store passwords only in
a password manager; make an encrypted offline backup of the JKS. Public
certificate PEM and fingerprint are not private keys. The recommended setup
is Google-generated Play app signing key plus your separate upload key.
If the upload key is lost, use Google's upload-key reset process.

## 2. Build

Follow the [branching workflow](BRANCHING_WORKFLOW.md). Use the reviewed
`release` candidate for internal/staging acceptance. Promote it into `main`
only after validation and owner authorization. When publishing the same already
validated Play AAB, promote that artifact rather than rebuilding solely because
of a branch merge. Merging a branch does not upload or release an AAB.

Use a private, disposable clean Git checkout at the reviewed release commit.
Do not use the licensed shared Windows validation runner for real signing.
Close other Unity instances for that project. Do not publish, sync or let AI
inspect that checkout's Library, Temp, Logs, builds/private, Gradle caches or
logs. Unity/Gradle can materialize signing settings during a build, and a
crash may prevent cleanup. Keep signing host access restricted and clean
the disposable checkout/private build intermediates after retaining only
the verified AAB, checksum and non-sensitive evidence.

From repository root, the two legacy commands still work:

~~~powershell
.\client\Alzheimer.Client\build-android.ps1 -BuildMode Development
.\client\Alzheimer.Client\build-android.ps1 -BuildMode Release
~~~

First Play bundle (use a higher unused code if code 10 is already in Play):

~~~powershell
.\client\Alzheimer.Client\build-android.ps1 -BuildMode Play -VersionCode 10 -KeystorePath $key -UploadCertificatePath $cert -KeyAlias alzheimer-upload
~~~

Append -Interactive when the documented Personal-license batch-mode problem
occurs. Pass -UnityExe explicitly if auto-discovery fails.

The wrapper prompts for both passwords without echoing them; only the child
Unity process receives signing variables. Unity clears those environment
variables before the build. Its signing settings are cleared in finally
and Play-specific settings restored. No passwords are passed on the command
line, stored in the repository or needed by CI. This is not a promise that
Unity/Gradle never materialize credentials in memory, logs or intermediate
files. Do not share raw Play logs, even if a build fails.

The staged AAB must be freshly generated by Unity with its explicit success
marker and pass the public-certificate signature verifier before being
promoted to builds/android/Alzheimer-play.aab and checksummed. If a new build
fails, an older verified output can remain: check the command's successful
exit and bundle version before upload. Do not upload unverified staging files.

## 3. Verify the actual artifact (required for release)

~~~powershell
$aab = 'builds\android\Alzheimer-play.aab'
& "$jdk\bin\java.exe" scripts/VerifyPlayBundle.java $aab $cert
& "$jdk\bin\keytool.exe" -printcert -jarfile $aab
& "$jdk\bin\keytool.exe" -printcert -file $cert
Get-FileHash -Algorithm SHA256 -LiteralPath $aab
~~~

The verifier reads every content entry, rejects unsigned/modified archives,
wrong/multiple signers, the known Android Debug certificate and missing
required AAB entries. It does not parse the app manifest or validate the
full Android bundle format. A public certificate from the intended key
is required. It never reads a private key.

Download bundletool from https://github.com/google/bundletool/releases
and point $bundletool at the downloaded JAR.

~~~powershell
& "$jdk\bin\java.exe" -jar $bundletool validate --bundle=$aab
& "$jdk\bin\java.exe" -jar $bundletool dump manifest --bundle=$aab --module=base
& "$jdk\bin\java.exe" -jar $bundletool dump config --bundle=$aab | Select-String 'alignment'
~~~

Confirm valid bundle structure; com.abdojat.alzheimer; version 1.6.2/code 10
(or actual requested code); minimum API 26, target API 36; non-debuggable;
cleartext disabled; INTERNET and VIBRATE permissions; landscape game layout;
ARM64 lib directories and no unexpected permissions. For uncompressed
native libraries require PAGE_ALIGNMENT_16K. Verify every native ELF
LOAD-segment alignment (at least 16 KB) and APK ZIP alignment per Android's
page-size documentation, then install and run on a 16 KB device/emulator.
The presence of ARM64 or a recent Unity version alone does not establish
16 KB compatibility.

Retain the checksum, public upload-certificate fingerprint, manifest
summary, verified Git commit, native symbol files privately, and sanitized
validation summary; do not publish raw signing build logs.

## 4. Internal testing

- Register the developer account if necessary; finish identity/device/account
  verification as requested by Google. In Play Console create a game with
  the permanent package and choose the correct pricing/language/categories.
- Test and release > Testing > Internal testing > create release. Accept Play
  App Signing with Google's generated app signing key, upload the locally
  verified AAB and review all warnings. Do not upload the JKS.
- Create an email list of trusted testers (up to 100), roll out to Internal
  testing, and share the opt-in link. Install from Play on a physical Android
  device and verify Play's app-signing certificate (different from upload).
- Exercise clean install, upgrade from a Play build with a higher version code,
  foreground/background, force-stop and relaunch, connection recovery and
  grace expiry. Verify English/Arabic, landscape and larger-screen layouts,
  haptics, and private card projections during mixed Android/browser play.
- To use the existing hardware soak harness with a Play-installed client on
  its supported landscape geometry, set the package for its process only:

~~~powershell
$env:ALZHEIMER_ANDROID_PACKAGE = 'com.abdojat.alzheimer'
node scripts/android-browser-soak.cjs SIX_DIGIT_ROOM 60
Remove-Item Env:ALZHEIMER_ANDROID_PACKAGE
~~~

Use a real six-digit room code in place of SIX_DIGIT_ROOM. Preserve the
fixture's foreground and geometry safety checks; do not run it on unrelated
apps. Internal testing is not production readiness.

Before closed/production testing complete the store listing, content rating,
privacy policy and Data safety review (display names, reconnect/session data,
server and third-party logs/SDKs, retention, diagnostics), UGC moderation
assessment, account/data deletion assessment if applicable, and stability
acceptance. The roadmap's Android reconnect credential protection and
in-memory server persistence limitations remain unresolved. Do not claim
that signing solves them. Personal developer accounts created after
November 13, 2023 require at least 12 opted-in closed testers for 14 continuous
days before applying for production access; internal tests do not count.

## No-secret regression tests

~~~powershell
.\scripts\test-android-build-preflight.ps1
python scripts/test-play-bundle-verifier.py
node --check scripts/android-browser-soak.cjs
~~~

These run on the hosted preflight workflow; the Java test creates temporary
synthetic bundles and disposable keys (not an actual Android player build).
The manually dispatched licensed Windows workflow runs the Unity
BuildAndroid.ValidateBuildProfiles self-check plus ordinary Unity Play Mode
tests and both APK builds. It never receives upload-key secrets. Run that
workflow only for trusted, reviewed code.

## Official requirements verified 2026-12-18

- Target API: https://support.google.com/googleplay/android-developer/answer/11926878
- Play App Signing: https://developer.android.com/studio/publish/app-signing
- 16 KB pages: https://developer.android.com/guide/practices/page-sizes
- Technical quality: https://support.google.com/googleplay/android-developer/answer/17492799
- Internal/closed tests: https://support.google.com/googleplay/android-developer/answer/9845334
- Personal account testing: https://support.google.com/googleplay/android-developer/answer/14151465
- Data safety: https://support.google.com/googleplay/android-developer/answer/10787469

Google's current phone app submission target is API 36. Check current Play
Console requirements for the account and actual release date. No owner key,
production AAB, Play package registration, internal distribution or physical
acceptance is claimed by this implementation.
