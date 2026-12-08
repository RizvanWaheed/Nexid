#!/bin/sh
# Loads Docker secrets into the configuration keys the services read, then starts the service.
set -eu
if [ -n "${NEXID_INTERNAL_KEY_FILE:-}" ] && [ -f "$NEXID_INTERNAL_KEY_FILE" ]; then
  Nexid__Internal__SigningKey="$(tr -d '\r\n' < "$NEXID_INTERNAL_KEY_FILE")"
  export Nexid__Internal__SigningKey
fi
# Authorization services (src/Services/Authz.*) sign their service-to-service tokens with their own key.
if [ -n "${AUTHZ_INTERNAL_KEY_FILE:-}" ] && [ -f "$AUTHZ_INTERNAL_KEY_FILE" ]; then
  Authz__Internal__SigningKey="$(tr -d '\r\n' < "$AUTHZ_INTERNAL_KEY_FILE")"
  export Authz__Internal__SigningKey
fi
if [ -n "${NEXID_DB_PASSWORD_FILE:-}" ] && [ -f "$NEXID_DB_PASSWORD_FILE" ]; then
  password="$(tr -d '\r\n' < "$NEXID_DB_PASSWORD_FILE")"
  # Identity services read ConnectionStrings:Nexid / NexidRead, authorization services ConnectionStrings:Authz / AuthzRead.
  for name in Nexid NexidRead Authz AuthzRead; do
    eval "value=\${ConnectionStrings__$name:-}"
    if [ -n "$value" ]; then
      value="$(printf '%s' "$value" | sed "s|__FROM_FILE__|$password|")"
      eval "ConnectionStrings__$name=\$value"
      export "ConnectionStrings__$name"
    fi
  done
fi
# Biometric modality services: the active template key (and retired keys still needed until templates are rewrapped).
#   BIO_TEMPLATE_KEY_FILE + BIO_TEMPLATE_KEY_ID      the key new templates are encrypted with
#   BIO_TEMPLATE_PREVIOUS_KEYS_FILE                  optional, lines "<id>=<base64 key>" of older keys
if [ -n "${BIO_TEMPLATE_KEY_FILE:-}" ] && [ -f "$BIO_TEMPLATE_KEY_FILE" ]; then
  id="${BIO_TEMPLATE_KEY_ID:?BIO_TEMPLATE_KEY_ID is required with BIO_TEMPLATE_KEY_FILE}"
  Nexid__Biometrics__TemplateProtection__ActiveKeyId="$id"
  export Nexid__Biometrics__TemplateProtection__ActiveKeyId
  export "Nexid__Biometrics__TemplateProtection__Keys__$id=$(tr -d '\r\n' < "$BIO_TEMPLATE_KEY_FILE")"
fi
if [ -n "${BIO_TEMPLATE_PREVIOUS_KEYS_FILE:-}" ] && [ -f "$BIO_TEMPLATE_PREVIOUS_KEYS_FILE" ]; then
  while IFS='=' read -r id key || [ -n "$id" ]; do
    id="$(printf '%s' "$id" | tr -d '\r ')"; key="$(printf '%s' "$key" | tr -d '\r ')"
    case "$id" in ''|\#*) continue ;; esac
    export "Nexid__Biometrics__TemplateProtection__Keys__$id=$key"
  done < "$BIO_TEMPLATE_PREVIOUS_KEYS_FILE"
fi
exec dotnet "$APP_DLL"
