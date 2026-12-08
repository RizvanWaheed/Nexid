# Nexid — microservice identity platform (.NET 10 + Angular 22)

Nexid is a multi-tenant identity platform. It covers these areas:

* **Single sign-on:** OIDC, OAuth 2.0, SAML 2.0 and WS-Federation.
* **Legacy and network access:** an LDAP server for legacy apps and RADIUS for VPN, Wi-Fi and network devices.
* **Provisioning and enterprise sign-in:** SCIM 2.0 provisioning and Kerberos (Windows) sign-in.
* **Sign-in methods:** passkeys, TOTP, per-app MFA, social and enterprise federation (OIDC and SAML), LDAP/AD and biometrics.
* **Biometrics:** face (with passive liveness), fingerprint, iris, palm print, retina, finger vein, palm vein, hand geometry, ear and gait, one microservice per modality. Biometric sign-in (user name + biometric, second factor, or identify-only), self-service and supervised enrollment, per-organisation encrypted templates, and a `/v1/biometrics` API with clients for 13 platforms ([Configuring biometrics](docs/guides/server/biometrics.md)).
* **Operations and compliance:** tenant hierarchies, a hash-chained audit trail, SIEM streaming, LGPD data-subject requests and identity governance.
* **Authorization:** separate microservices for role-based (RBAC), group-based, attribute-based (ABAC) and relationship-based (ReBAC, Zanzibar-style) access control, combined by an OpenID AuthZEN decision point. Each organisation chooses its models and how entitlements reach applications: as token claims, in Redis or through an API after authentication. A .NET SDK enforces both ([Authorization Guide](docs/books/authorization.md)).
* **Languages:** English (default) plus the 25 Keycloak community languages on the sign-in pages, consoles and e-mails, chosen per organisation, with right-to-left layout for Persian ([Configuring languages](docs/guides/server/localization.md)).

The codebase follows three rules:

* **One service per protocol and per authentication method.** Each service has its own schema (or table prefix) in one database.
* **CQRS.** Every endpoint dispatches one command or query to a single handler; queries can read from a replica (`ConnectionStrings:NexidRead`).
* **Four database engines from one build.** PostgreSQL, SQL Server (incl. Always On), Oracle and MySQL, selected with `Database:Provider`.
* **Clean Architecture in every service.** Each service has four projects: `Domain → Application → Infrastructure → Api`. Project references enforce the layering, and `tests/Nexid.Tests/Architecture/LayerRulesTestsArchitecture.cs` checks it.
* **One type per file**, in both C# and TypeScript.

```
src/SideCar/
  Common/Nexid.Common.SharedKernel           Both platforms: WireNames, domain exceptions (NexidException, DomainValidation…), ITenantOwned
  Common/Nexid.Common.Application            Both platforms: CQRS (dispatcher, pipeline, Outcome), ITenantScope, CSV writer
  Common/Nexid.Common.Infrastructure         Both platforms: TenantScopedDbContext, 4 database engines, portable model, leases, initializer
  Common/Nexid.Common.Web                    Both platforms: IEndpoint + MapEndpoints, Outcome → IResult, problem results
  Authentication/Nexid.Auth.SharedKernel     Identity domain primitives: enums (AppProtocol, LoginMethods…), policies, ClaimTypeUris
  Authentication/Nexid.Auth.Application      Ports and contracts: service-client interfaces, IAssertionIssuer, ICurrentUser, events, audit
  Authentication/Nexid.Auth.Infrastructure   Adapters: typed HTTP clients, internal tokens, outbox/event bus, ServiceDbContext (+ bus tables), hosting
  Authentication/Nexid.Auth.Web              Edge: CurrentUser, endpoint groups (edge/admin/internal), problem details
  Authorization/Nexid.Authz.SharedKernel     Authorization building blocks (used only by the Authz.* services): Effect, CombiningAlgorithm, SubjectKey
  Authorization/Nexid.Authz.Expressions      NAEL, the expression language of ABAC rules and dynamic groups
  Authorization/Nexid.Authz.Application · .Infrastructure · .Web   revisions, meta tables, service tokens, policies
  Biometrics/Nexid.Bio.SharedKernel          Biometric building blocks (on Nexid.Auth.*): modalities, positions, templates, replicas, routes
  Biometrics/Nexid.Bio.Application · .Infrastructure · .Web · .Modality   capture pipeline, CQRS features, AES-GCM templates,
                                             ONNX/SkiaSharp engines, 1:N gallery, API scheme (audience nexid-biometrics), modality host
src/Gateway/Nexid.Gateway               YARP edge: cookie → context token, tenant resolution, CSRF, rate limits, SPA
src/Services/
  Protocol.Shared/Nexid.Protocols.OpenIddict   OpenIddict server setup + token principal factory (shared by OIDC and OAuth)
  Protocol.Shared/Nexid.Protocols.Saml.Core    Hardened XML, bindings, XML-DSig (XSW-safe), XML-Enc, metadata, SAML 1.1/2.0 writers
  Protocol.Oidc          OpenID Connect provider: authorize, userinfo, end-session, discovery, JWKS
  Protocol.OAuth         OAuth 2.0: token (code, refresh, client credentials, device), introspection, revocation, device flow, clients
  Protocol.Saml          SAML 2.0 IdP (SSO Redirect/POST, SP- and IdP-initiated, front-channel SLO) and SP (enterprise IdP sign-in)
  Protocol.WsFederation  WS-Federation passive STS: wsignin1.0 (SAML 1.1/2.0 tokens), wsignout/cleanup, federation metadata
  Protocol.LdapServer    Read-only LDAPv3 server (389/636, StartTLS): per-application virtual directory, service accounts, binds with MFA
  Protocol.Radius        RADIUS (RFC 2865/3579) on UDP 1812: PAP + TOTP (Access-Challenge or appended code), Message-Authenticator
  Protocol.Scim          SCIM 2.0 service provider: Users, Groups, PATCH, filters, discovery; per-client bearer tokens
  Auth.Kerberos          Integrated Windows Authentication (SPNEGO / GSSAPI), realm → tenant mapping
  Auth.Password · Auth.Totp · Auth.Passkey · Auth.Federation · Auth.Ldap     Sign-in factors
  AppRegistry            Applications of every protocol and their policy decision point (login methods, MFA, assignment, claims)
  Session · Directory · Tenant · Governance · Audit · Privacy                 Platform services
  Authz.Decision         Authorization (one microservice per model; building blocks Nexid.Authz.* above, schemas authz_*, own
                         service tokens). Policy decision point: AuthZEN 1.0, engine bindings, combining algorithms, cache, decision log
  Authz.Rbac             Roles, inheritance, scoped/time-bound assignments, separation of duty
  Authz.Groups           Static and rule-based groups, nesting, permit/deny grants, directory sync
  Authz.Abac             Attribute policies (NAEL), obligations, attribute catalogue
  Authz.Rebac            Zanzibar: schema DSL, MVCC tuples, check / expand / lookup / watch
  Auth.Biometric         The organisation's biometric policy and options, self-service enrollment, biometric factor projection
  Bio.Subjects           Biometric subject registry (schema bio_subjects); replicated to the modalities through events
  Bio.Face · Bio.Fingerprint · Bio.Iris · Bio.PalmPrint · Bio.Retina · Bio.FingerVein · Bio.PalmVein · Bio.HandGeometry · Bio.Ear · Bio.Gait
                         One service per modality (schema bio_<modality>): quality, liveness, template CRUD, 1:1 and 1:N
                         matching, and its own biometric sign-in endpoints (1:1, MFA, identify-only)
src/Sdk/Nexid.Authz.Client              AuthZEN client + ASP.NET Core RequireAccess (fail closed), cache delivery of entitlements
tests/Nexid.Tests        xUnit: architecture rules, protocol codecs and validation, RFC vectors, routes
tests/Nexid.Authz.Tests  xUnit: NAEL, RBAC, groups, ABAC, ReBAC checker, combining, bindings, SDK, layering
tests/Nexid.Bio.Tests    xUnit: template protection, replicas, retention, embeddings, face geometry, models on 4 engines, layering
web/                     Angular 22 (standalone, zoneless, signals)
deploy/                  NGINX front end, Docker Swarm stack
```

## Clean Architecture

| Layer | May reference | Contains |
|---|---|---|
| `X.Domain` | SharedKernel | Entities, value objects, protocol rules, with no framework dependencies. Examples: `SamlServiceProvider.ResolveAcs`, `DistinguishedNameServices`, LDAP filters, `RadiusClient`, `KerberosPrincipal`, `RedirectUriPolicy`. |
| `X.Application` | own Domain, Nexid.Auth.Application | Use cases (interactors and services), ports (`ISamlCodecAbstractions`, `ICertificateFactoryAbstractions`, `ISecretHasherAbstractions`, `I{X}DbContext`), contracts and event handlers. |
| `X.Infrastructure` | own Application, Nexid.Auth.Infrastructure, shared protocol libraries | EF Core `DbContext`, protocol codecs and adapters, and hosted workers. Examples: SAML XML, BER/ASN.1 LDAP, the RADIUS packet code, OpenIddict and listeners. |
| `X.Api` | own Infrastructure, Nexid.Auth.Web | `Program`, HTTP endpoints and controllers, and HTTP-specific adapters. |

Services never reference each other. Cross-service data flows through internal HTTP APIs (queries) or outbox events (state changes).

## Protocols

| Protocol | Service | Endpoints | Notes |
|---|---|---|---|
| OpenID Connect | `oidc` | `/connect/authorize`, `/connect/userinfo`, `/connect/endsession`, `/.well-known/*` | `prompt`, `max_age`, `acr_values` MFA, PKCE required. Uses the App Registry PDP. |
| OAuth 2.0 | `oauth` | `/connect/token`, `/introspect`, `/revoke`, `/device`, `/verify` | Every refresh re-checks the session and the policy. Revocation on leaver, suspension and erasure. Supports RFC 8628 device flow. |
| SAML 2.0 IdP | `saml` | `/saml/{tenant}/metadata`, `/sso`, `/sso/init/{appId}`, `/slo`, `/slo/start` | Signed and encrypted assertions. ACS allow-list. NameID formats. Attribute profiles: basic, OID and WS-*. Front-channel SLO chain. |
| SAML 2.0 SP | `saml` | `/api/auth/saml/{idpId}`, `/saml/{tenant}/sp/acs`, `/sp/metadata` | XSW defences, replay cache in the database, JIT provisioning and e-mail linking. |
| WS-Federation | `wsfed` | `/wsfed/{tenant}`, `/wsfed/{tenant}/FederationMetadata/2007-06/FederationMetadata.xml` | SAML 1.1 tokens (SharePoint, WIF) or SAML 2.0. Handles `wfresh` and `wauth`. |
| LDAP server | `ldapserver` | TCP 389 (StartTLS), 636 (LDAPS) | Base DN `o={app},dc={tenant},dc=nexid`. Supports bind, search (full filters, paging), compare and Who-am-I. Writes are refused. |
| RADIUS | `radius` | UDP 1812 | NAS clients are identified by source IP or CIDR. Message-Authenticator is required. Roles are sent as `Filter-Id`. Status-Server is supported. |
| Kerberos | `kerberos` | `/api/auth/kerberos` | SPNEGO through GSSAPI with a keytab. Kerberos only; NTLM is rejected. Issues the `kerberos` amr. |
| SCIM 2.0 | `scim` | `/scim/v2/{tenant}/{Users,Groups,ServiceProviderConfig,ResourceTypes,Schemas}` | Handles Entra ID and Okta PATCH dialects. `DELETE` deprovisions. Rehire reuses the identity. |

Each application in the App Registry has exactly one protocol. Its **protocol key** identifies it:

* `client_id`
* SAML entity id
* WS-Fed realm
* LDAP organisation
* RADIUS group

Client ids are globally unique. All other keys are unique per tenant.

Every protocol service calls `POST internal/applications/{id}/decide`. The response contains:

* `allow`, `login_required`, `mfa_required` or `denied`
* the released claims, with their ID-token and access-token destinations

This applies one sign-in policy across all protocols.

## Architecture

```
Browser ──TLS──▶ NGINX/Keepalived ──▶ Gateway (YARP) ──X-Nexid-Context (HS256, 2 min)──▶ HTTP microservices
LDAP clients ──389/636──▶ ldapserver      NAS ──1812/udp──▶ radius        (published mode=host on each node)
                                   PostgreSQL | SQL Server | Oracle | MySQL: one schema (or prefix) per service + bus.events
```

### Sign-in protocol
1. A **factor service** returns a 2-minute signed assertion with RFC 8176 `amr` values:
   * Password and passkey.
   * Federation via OIDC/social or SAML.
   * LDAP and Kerberos.
2. `POST /api/session/establish` validates the assertion. `AssertionPolicySecurity` fixes which issuer may assert which `amr` and stage. Replay is blocked by consumed `jti`.
3. MFA happens through a pending token and a TOTP or passkey Stage-2 assertion. Step-up rotates the session token.
4. Protocol services read the session through the gateway context token and ask the App Registry for a decision. When the decision is not `allow`, they send the browser to `/login` or `/login/mfa`. The resume URL carries `nexid_app` so that the login page shows the application.

### Trust boundaries
* Only the gateway is published on HTTP. The LDAP and RADIUS listeners are published directly because they are not HTTP.
* `/internal/*` is blocked at NGINX and at the gateway.
* Services accept user context only from the gateway issuer. Factor and pending tokens never authenticate a request.
* Each tenant's SAML and WS-Fed signing keys are generated per tenant and stored encrypted with Data Protection. They are rotated 30 days before they expire.
* The internal API works the same for every protocol: LDAP binds and RADIUS requests verify passwords through the Password service. This applies lockout and LDAP delegation. TOTP is checked through the TOTP service.

### Events

| Event | Producer | Consumers |
|---|---|---|
| `UserStatusChanged` | Directory | Session (revoke), OAuth (revoke grants), Governance |
| `UserErasureRequested` → `UserErased` | Privacy → Directory | every holder deletes (OAuth, SAML, WS-Fed, …) |
| `ApplicationChanged` / `ApplicationDeleted` | App Registry | Directory; OAuth/SAML/WS-Fed/LDAP/RADIUS delete their protocol settings |
| `TenantChanged` | Tenant | every service (cache invalidation) |
| `AuditRecorded` | every service | Audit (hash chain + SIEM) |

## Public routes (gateway → owner)

| Prefix | Service |
|---|---|
| `/connect/{token,introspect,revoke,device,verify}` | OAuth |
| `/connect/*`, `/.well-known/*` | OIDC |
| `/saml/*`, `/api/auth/saml/*`, `/api/admin/saml/*` | SAML |
| `/wsfed/*` | WS-Federation |
| `/api/auth/kerberos`, `/api/admin/kerberos/*` | Kerberos |
| `/scim/*`, `/api/admin/scim/*` | SCIM |
| `/api/admin/apps/{id}/{oauth,saml,wsfed,ldap,radius}` | that protocol's service |
| `/api/admin/apps/{id}/{roles,assignments}` | Directory |
| `/api/admin/apps/*`, `/api/onboarding/reference-client` | App Registry |
| `/api/session/*`, `/api/auth/{password,totp,passkey,external}/*`, `/api/admin/ldap/*`, … | Session and the factor services (unchanged) |
| `/access/v1/*`, `/.well-known/authzen-configuration`, `/v1/decision/*` | authz-decision |
| `/v1/rbac/*` · `/v1/groups/*` · `/v1/abac/*` · `/v1/rebac/*` | authz-rbac · authz-groups · authz-abac · authz-rebac |
| `/api/auth/biometric/<modality>/{sign-in,mfa,identify}` | bio-&lt;modality&gt; |
| `/api/auth/biometric/options`, `/api/account/biometrics/*`, `/api/admin/biometrics/policy` | biometric |
| `/v1/biometrics/subjects/*`, `/v1/biometrics/modalities`, `/api/admin/biometrics/subjects/*` | bio-subjects |
| `/v1/biometrics/<modality>/*`, `/api/admin/biometrics/<modality>/*` | bio-&lt;modality&gt; |

## Run locally

```bash
docker compose up --build             # http://localhost:8080 — tenant "acme", admin@acme.test
                                      # LDAP on localhost:389 (plain binds allowed in Development), RADIUS on localhost:1812/udp
cd web && npm install && npm start    # optional Angular dev server on :4200
```

Or run everything from source with **Aspire 17** (dashboard with logs, traces and metrics; breakpoints in any service):

```bash
cd web && npm install && cd ..
aspire run --project src/Aspire/Nexid.AppHost                                  # PostgreSQL
aspire run --project src/Aspire/Nexid.AppHost -- --Nexid:Database=Oracle       # or SqlServer, MySql
```

See [Get started with Aspire](docs/guides/getting-started/aspire.md).

### Client examples

[`examples/`](examples/README.md) has runnable clients of every protocol in .NET, Node.js/TypeScript, Java/Spring Boot,
Python and PHP: OIDC web apps, a SPA, APIs, client credentials, device flow, SAML, WS-Federation, Kerberos, LDAP, RADIUS,
SCIM and Nexid Authorization. `python3 examples/seed/seed.py` registers everything they need on the local stack.

## Production (Docker Swarm)

1. Build one image per service from the parameterised `Dockerfile`:
   * `--target gateway` for the gateway.
   * `--target kerberos` for the Kerberos service. This image adds the MIT GSSAPI libraries.
   * `--target service` for all other services.
2. Create these secrets:
   * `nexid_internal_key`
   * `nexid_db_password`
   * `nexid_oidc_signing`: shared by the OIDC and OAuth services.
   * `nexid_ldaps_cert`
   * `nexid_krb5_keytab`: must contain `HTTP/<public host>@REALM`.
   * `nexid_krb5_conf`
3. Run `docker stack deploy -c deploy/docker-stack.yml nexid` with these variables set:
   * `REGISTRY`, `TAG`, `PG_HOST`, `PUBLIC_ORIGIN`, `BASE_DOMAIN`
   * `OIDC_CERT_PASSWORD`, `LDAPS_CERT_PASSWORD`
   * `LDAP_PUBLIC_HOST`, `RADIUS_PUBLIC_HOST`
4. Put NGINX and Keepalived in front for HTTPS. Point LDAP clients and NAS devices at the Keepalived VIP.
   * The LDAP server and RADIUS run globally in host mode. RADIUS must see the real NAS source address, which rules out the routing mesh.

| Setting | Service | Notes |
|---|---|---|
| `Nexid:Signing:*` | oidc, oauth | Same PKCS#12 on every OIDC and OAuth replica. |
| `Nexid:LdapServer:*` | ldapserver | `Suffix`, ports, `CertificatePath`, `RequireSecureBind` (default true), `MaxSizeLimit`, `CacheSeconds`, `PublicHost`. |
| `Nexid:Radius:*` | radius | `Port`, `PublicHost`, `MaxConcurrency`. |
| `KRB5_KTNAME`, `KRB5_CONFIG` | kerberos | The keytab and the realm configuration. |
| `ConnectionStrings:Redis` | all | Distributed cache. RADIUS challenge state uses it to work across replicas. |

## Tests

`dotnet test --solution Nexid.slnx` (xUnit.net v3 on Microsoft.Testing.Platform) runs the following:
* **Architecture rules:**
  * Layer references.
  * No ASP.NET Core in the inner layers.
  * One service per protocol.
* **SAML:**
  * Signature verification, tampering, untrusted keys and XSW attacks.
  * DTD refusal and redirect-binding signatures.
  * Full IdP→SP round trips, plain and encrypted.
  * Audience and InResponseTo checks, and metadata round trips.
* **WS-Federation:**
  * SAML 1.1 and 2.0 token signatures.
  * Reply-URL allow-list.
* **LDAP server:**
  * DN parsing and escaping, and the DIT layout.
  * Filter evaluation.
  * BER decoding of bind and search requests with nested filters and paging.
  * Entry encoding, refusal of write operations and long-form framing.
* **RADIUS:**
  * PAP password recovery.
  * Message-Authenticator and Response Authenticator.
  * Malformed packets and CIDR validation.
* **SCIM:**
  * Filter grammar, query translation and Entra-style PATCH.
  * Group member patches and resource round trips.
* **Kerberos:** principal parsing and realm mapping.
* **OAuth and OIDC:** redirect-URI policy, `max_age`, `acr_values` and protocol-key scope.
* **Localization:** language codes and aliases, `ui_locales`/profile/default resolution, admin validation, complete e-mail catalogs for every language, and the additive schema upgrade on all four engines.
* **Authorization** (`tests/Nexid.Authz.Tests`): NAEL semantics (errors are not false), RBAC scopes and inheritance, group nesting and deny-overrides, ABAC Indeterminate, ReBAC union/intersection/exclusion/arrows/wildcards/cycles, every combining algorithm, binding resolution, AuthZEN batch merging, SDK subjects, layering and one endpoint per file.
* **Biometrics** (`tests/Nexid.Bio.Tests`, and `Biometric/` in Nexid.Tests): AES-GCM template binding to tenant, subject and position, key rotation, replica ordering and tombstones, retention, embedding codec and scoring, face alignment, every modality's model on all four engines, layering; login policy validation, RFC 8176 amr, relay result parsing, assertion policy (never a complete sign-in).
* **Earlier suites:** TOTP vectors, assertion policy, internal tokens, audit chain, webhooks, HIBP, LDAP connector, plan limits and gateway routes.

## Documentation

See [docs/README.md](docs/README.md): getting-started and server guides, the Server Administration, Securing Applications, Server Developer, Data Model, Authorization and Upgrading books, generated REST API and configuration references, and release notes. The documentation website is `docs/html/index.html` (rebuild with `python3 docs/tools/build_site.py`).
