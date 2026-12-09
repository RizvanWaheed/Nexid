#!/bin/sh
# Builds and tags one service image: scripts/build-image.sh <service> [tag]
# REGISTRY defaults to "nexid". Resolves the Api project from the service name and picks the Dockerfile target.
set -eu
name="$1"; tag="${2:-${TAG:-latest}}"; registry="${REGISTRY:-nexid}"
case "$name" in
  gateway)     project=src/Gateway/Nexid.Gateway/Nexid.Gateway.csproj; target=gateway ;;
  session)     project=src/Services/Session/Nexid.Session.Api/Nexid.Session.Api.csproj ;;
  password)    project=src/Services/Auth.Password/Nexid.Auth.Password.Api/Nexid.Auth.Password.Api.csproj ;;
  totp)        project=src/Services/Auth.Totp/Nexid.Auth.Totp.Api/Nexid.Auth.Totp.Api.csproj ;;
  otp)         project=src/Services/Auth.Otp/Nexid.Auth.Otp.Api/Nexid.Auth.Otp.Api.csproj ;;
  passkey)     project=src/Services/Auth.Passkey/Nexid.Auth.Passkey.Api/Nexid.Auth.Passkey.Api.csproj ;;
  federation)  project=src/Services/Auth.Federation/Nexid.Auth.Federation.Api/Nexid.Auth.Federation.Api.csproj ;;
  ldap)        project=src/Services/Auth.Ldap/Nexid.Auth.Ldap.Api/Nexid.Auth.Ldap.Api.csproj ;;
  kerberos)    project=src/Services/Auth.Kerberos/Nexid.Auth.Kerberos.Api/Nexid.Auth.Kerberos.Api.csproj; target=kerberos ;;
  appregistry) project=src/Services/AppRegistry/Nexid.AppRegistry.Api/Nexid.AppRegistry.Api.csproj ;;
  oauth)       project=src/Services/Protocol.OAuth/Nexid.Protocol.OAuth.Api/Nexid.Protocol.OAuth.Api.csproj ;;
  oidc)        project=src/Services/Protocol.Oidc/Nexid.Protocol.Oidc.Api/Nexid.Protocol.Oidc.Api.csproj ;;
  saml)        project=src/Services/Protocol.Saml/Nexid.Protocol.Saml.Api/Nexid.Protocol.Saml.Api.csproj ;;
  wsfed)       project=src/Services/Protocol.WsFederation/Nexid.Protocol.WsFederation.Api/Nexid.Protocol.WsFederation.Api.csproj ;;
  ldapserver)  project=src/Services/Protocol.LdapServer/Nexid.Protocol.LdapServer.Api/Nexid.Protocol.LdapServer.Api.csproj ;;
  radius)      project=src/Services/Protocol.Radius/Nexid.Protocol.Radius.Api/Nexid.Protocol.Radius.Api.csproj ;;
  scim)        project=src/Services/Protocol.Scim/Nexid.Protocol.Scim.Api/Nexid.Protocol.Scim.Api.csproj ;;
  directory)   project=src/Services/Directory/Nexid.Directory.Api/Nexid.Directory.Api.csproj ;;
  tenant)      project=src/Services/Tenant/Nexid.Tenant.Api/Nexid.Tenant.Api.csproj ;;
  governance)  project=src/Services/Governance/Nexid.Governance.Api/Nexid.Governance.Api.csproj ;;
  audit)       project=src/Services/Audit/Nexid.Audit.Api/Nexid.Audit.Api.csproj ;;
  privacy)     project=src/Services/Privacy/Nexid.Privacy.Api/Nexid.Privacy.Api.csproj ;;
  *) echo "unknown service: $name" >&2; exit 1 ;;
esac
dll="$(basename "$project" .csproj).dll"
docker build --build-arg PROJECT="$project" --build-arg APP_DLL="$dll" --target "${target:-service}" -t "$registry/nexid-$name:$tag" .
[ "${PUSH:-0}" = "1" ] && docker push "$registry/nexid-$name:$tag" || true
