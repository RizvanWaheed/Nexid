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
exec dotnet "$APP_DLL"
