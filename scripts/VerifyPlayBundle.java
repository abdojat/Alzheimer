import java.io.InputStream;
import java.nio.file.Files;
import java.nio.file.Path;
import java.security.CodeSigner;
import java.security.MessageDigest;
import java.security.cert.Certificate;
import java.security.cert.CertificateFactory;
import java.security.cert.X509Certificate;
import java.util.HashSet;
import java.util.Locale;
import java.util.Set;
import java.util.jar.JarEntry;
import java.util.jar.JarFile;
import javax.naming.ldap.LdapName;

// Runs with Unity's bundled OpenJDK source-file launcher; never reads a private key.
// This verifies JAR signing and the required AAB entries, not protobuf manifest
// metadata, native library alignment, installability or Play Console acceptance.
public final class VerifyPlayBundle {
    private static boolean signatureMetadata(String name) {
        String upper = name.toUpperCase(Locale.ROOT);
        if (!upper.startsWith("META-INF/")) return false;
        String leaf = upper.substring("META-INF/".length());
        return !leaf.contains("/") && (leaf.equals("MANIFEST.MF")
            || leaf.endsWith(".SF") || leaf.endsWith(".RSA")
            || leaf.endsWith(".DSA") || leaf.endsWith(".EC")
            || leaf.startsWith("SIG-"));
    }

    private static X509Certificate certificate(Path path) throws Exception {
        try (InputStream input = Files.newInputStream(path)) {
            return (X509Certificate) CertificateFactory.getInstance("X.509").generateCertificate(input);
        }
    }

    private static boolean debugCertificate(X509Certificate certificate) throws Exception {
        return new LdapName(certificate.getSubjectX500Principal().getName()).getRdns()
            .stream().anyMatch(rdn -> rdn.getType().equalsIgnoreCase("CN")
                && String.valueOf(rdn.getValue()).trim().equalsIgnoreCase("Android Debug"));
    }

    static void verify(Path bundle, X509Certificate expected) throws Exception {
        expected.checkValidity();
        if (debugCertificate(expected)) throw new SecurityException("Android Debug certificate is not allowed.");
        try (JarFile jar = new JarFile(bundle.toFile(), true)) {
            if (jar.getManifest() == null) throw new SecurityException("Bundle has no signing manifest.");
            Set<String> entries = new HashSet<>();
            byte[] buffer = new byte[65536];
            var enumeration = jar.entries();
            while (enumeration.hasMoreElements()) {
                JarEntry entry = enumeration.nextElement();
                String name = entry.getName();
                if (!entries.add(name)) throw new SecurityException("Duplicate archive entry.");
                if (entry.isDirectory() || signatureMetadata(name)) continue;

                // JarFile performs digest/signature verification only after the stream
                // has been fully consumed. Never trust a certificate listing alone.
                try (InputStream input = jar.getInputStream(entry)) {
                    while (input.read(buffer) != -1) { /* consume */ }
                }
                CodeSigner[] signers = entry.getCodeSigners();
                if (signers == null || signers.length != 1)
                    throw new SecurityException("Bundle content is unsigned or has multiple signers.");
                Certificate leaf = signers[0].getSignerCertPath().getCertificates().get(0);
                if (!expected.equals(leaf))
                    throw new SecurityException("Bundle signer does not match the expected upload certificate.");
            }
            JarEntry config = jar.getJarEntry("BundleConfig.pb");
            JarEntry manifest = jar.getJarEntry("base/manifest/AndroidManifest.xml");
            if (config == null || config.isDirectory() || config.getSize() <= 0
                || manifest == null || manifest.isDirectory() || manifest.getSize() <= 0)
                throw new SecurityException("Missing required Android App Bundle content.");
        }
    }

    public static void main(String[] args) {
        if (args.length != 2) {
            System.err.println("Usage: java VerifyPlayBundle.java BUNDLE.aab UPLOAD_CERT.pem");
            System.exit(2);
        }
        try {
            X509Certificate expected = certificate(Path.of(args[1]));
            verify(Path.of(args[0]), expected);
            byte[] fingerprint = MessageDigest.getInstance("SHA-256").digest(expected.getEncoded());
            StringBuilder hex = new StringBuilder();
            for (byte b : fingerprint) hex.append(String.format(Locale.ROOT, "%02X", b & 0xFF));
            System.out.println("ALZHEIMER_PLAY_SIGNATURE_VERIFIED SHA256=" + hex);
        } catch (Exception failure) {
            // No passwords or private key paths are ever supplied to this verifier.
            System.err.println("Play bundle rejected: " + failure.getClass().getSimpleName()
                + ": " + failure.getMessage());
            System.exit(1);
        }
    }
}
