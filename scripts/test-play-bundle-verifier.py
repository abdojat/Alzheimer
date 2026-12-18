"""JAR signature regression fixtures. All keys are disposable; no owner credentials."""
import pathlib
import shutil
import subprocess
import tempfile
import warnings
import zipfile

VERIFIER = pathlib.Path(__file__).with_name("VerifyPlayBundle.java").resolve()
# Public, disposable fixture password. NEVER use it for an actual upload key.
TEST_PASSWORD = "disposable-fixture-only"
JARSIGNER = [shutil.which("jarsigner")] if shutil.which("jarsigner") else [
    "java", "-m", "jdk.jartool/sun.security.tools.jarsigner.Main"
]


def run(*args, expected=0):
    result = subprocess.run([str(x) for x in args], capture_output=True, text=True)
    if (result.returncode == 0) != (expected == 0):
        raise AssertionError(f"Unexpected result ({result.returncode}):\n{result.stdout}\n{result.stderr}")
    return result.stdout


with tempfile.TemporaryDirectory(prefix="alzheimer-disposable-test-") as directory:
    root = pathlib.Path(directory)

    def create_key(alias, cn):
        store = root / (alias + ".jks")
        cert = root / (alias + ".pem")
        run("keytool", "-genkeypair", "-keystore", store, "-storetype", "JKS",
            "-storepass", TEST_PASSWORD, "-keypass", TEST_PASSWORD, "-alias", alias,
            "-dname", f"CN={cn}", "-keyalg", "RSA", "-keysize", "2048", "-validity", "30")
        run("keytool", "-exportcert", "-rfc", "-keystore", store, "-storepass",
            TEST_PASSWORD, "-alias", alias, "-file", cert)
        return store, cert

    def sign(bundle, store, alias):
        run(*JARSIGNER, "-keystore", store, "-storepass", TEST_PASSWORD,
            "-keypass", TEST_PASSWORD, bundle, alias)

    def verify(bundle, cert, expected=0):
        output = run("java", VERIFIER, bundle, cert, expected=expected)
        if expected == 0:
            assert "ALZHEIMER_PLAY_SIGNATURE_VERIFIED SHA256=" in output

    a, cert_a = create_key("fixture-a", "Disposable Upload A")
    b, cert_b = create_key("fixture-b", "Disposable Upload B")
    debug, cert_debug = create_key("fixture-debug", "Android Debug")

    unsigned = root / "unsigned.aab"
    with zipfile.ZipFile(unsigned, "w") as archive:
        archive.writestr("BundleConfig.pb", b"fixture, not an actual Android bundle")
        archive.writestr("base/manifest/AndroidManifest.xml", b"fixture manifest")
        archive.writestr("base/lib/arm64-v8a/libfixture.so", b"fixture library")
    verify(unsigned, cert_a, expected=1)

    signed = root / "signed.aab"
    shutil.copyfile(unsigned, signed)
    sign(signed, a, "fixture-a")
    verify(signed, cert_a)
    verify(signed, cert_b, expected=1)

    appended = root / "appended.aab"
    shutil.copyfile(signed, appended)
    with zipfile.ZipFile(appended, "a") as archive:
        archive.writestr("base/unsigned.bin", b"unsigned addition")
    verify(appended, cert_a, expected=1)

    modified = root / "modified.aab"
    with zipfile.ZipFile(signed) as original, zipfile.ZipFile(modified, "w") as archive:
        for name in original.namelist():
            content = original.read(name)
            archive.writestr(name, b"tampered" if name.endswith("libfixture.so") else content)
    verify(modified, cert_a, expected=1)

    duplicate = root / "duplicate.aab"
    shutil.copyfile(signed, duplicate)
    with warnings.catch_warnings(), zipfile.ZipFile(duplicate, "a") as archive:
        warnings.simplefilter("ignore", UserWarning)
        archive.writestr("BundleConfig.pb", b"duplicate")
    verify(duplicate, cert_a, expected=1)

    multiple = root / "multiple.aab"
    shutil.copyfile(signed, multiple)
    sign(multiple, b, "fixture-b")
    verify(multiple, cert_a, expected=1)

    debug_signed = root / "debug.aab"
    shutil.copyfile(unsigned, debug_signed)
    sign(debug_signed, debug, "fixture-debug")
    verify(debug_signed, cert_debug, expected=1)

    not_bundle = root / "not-bundle.aab"
    with zipfile.ZipFile(not_bundle, "w") as archive:
        archive.writestr("unrelated.txt", b"fixture")
    sign(not_bundle, a, "fixture-a")
    verify(not_bundle, cert_a, expected=1)

print("Play signature verifier: 9 fixture checks passed.")
