#!/usr/bin/env bash
# Generates RSA certificates for OIDC token signing and encryption (PKCS#12).
# Usage: scripts/generate-signing-cert.sh ./certs "a-strong-password"
# Rotate yearly: add the new certificate first, keep the old one published until issued tokens expire.
set -euo pipefail
OUT="${1:-./certs}"
PASS="${2:?password required}"
mkdir -p "$OUT"
for use in signing encryption; do
  openssl req -x509 -newkey rsa:3072 -sha256 -days 730 -nodes \
    -subj "/CN=Nexid ${use}" \
    -addext "keyUsage=critical,$([ "$use" = signing ] && echo digitalSignature || echo keyEncipherment)" \
    -keyout "$OUT/$use.key" -out "$OUT/$use.crt"
  openssl pkcs12 -export -inkey "$OUT/$use.key" -in "$OUT/$use.crt" -out "$OUT/$use.pfx" -passout "pass:$PASS"
  rm "$OUT/$use.key"
done
chmod 600 "$OUT"/*.pfx
echo "Set Nexid__Signing__SigningCertificatePath=$OUT/signing.pfx and Nexid__Signing__EncryptionCertificatePath=$OUT/encryption.pfx"
