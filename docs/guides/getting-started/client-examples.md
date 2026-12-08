---
title: Client examples
summary: Run working clients of every Nexid protocol — OIDC, OAuth, SAML, WS-Federation, Kerberos, LDAP, RADIUS, SCIM and Nexid Authorization — in .NET, Node.js, Java, Python, PHP, Go and Rust, plus Android, iOS, React Native and Flutter apps.
category: Getting started
order: 5
---

# Run the client examples

The repository's [`examples/`](../../../examples/README.md) directory holds runnable clients of every protocol Nexid
speaks, in seven server stacks: .NET 10, Node.js/TypeScript, Java 21 with Spring Boot 4.1, Python 3.12, PHP 8.3, Go 1.24
and Rust. There are also five mobile apps: Android in Java and Kotlin, iOS in Swift, React Native and Flutter. They all
run against a local stack and share one seeded tenant, so you can sign in as the same three users everywhere and see
the same authorization decisions from every API.

| Client type | .NET | Node.js | Java | Python | PHP | Go | Rust |
|---|---|---|---|---|---|---|---|
| OIDC web app, SPA, API | ✔ (MVC, Blazor, API) | ✔ (Express, SPA, NestJS) | ✔ (Spring Security) | ✔ (Flask, FastAPI) | ✔ (plain PHP, php-jwt; no SPA) | ✔ (net/http, go-oidc; no SPA) | ✔ (axum, jsonwebtoken; no SPA) |
| Client credentials, device flow | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ |
| SAML 2.0 SP | ✔ | ✔ | ✔ | ✔ | ✔ (php-saml) | ✔ (crewjam/saml) | ✔ (samael) |
| WS-Federation RP, Kerberos sign-in | ✔ | — | — | — | — | — | — |
| LDAP, RADIUS, SCIM | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ |
| Nexid Authorization (AuthZEN, RBAC, ABAC, ReBAC) | ✔ (SDK) | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ |

| Mobile app | Platform | Libraries |
|---|---|---|
| [Android (Java)](../../../examples/mobile/android-java/README.md) | Android 8+ | AppAuth-Android, Android Keystore |
| [Android (Kotlin)](../../../examples/mobile/android-kotlin/README.md) | Android 8+ | AppAuth-Android, coroutines, Android Keystore |
| [iOS (Swift)](../../../examples/mobile/ios-swift/README.md) | iOS 17+ | ASWebAuthenticationSession, CryptoKit, Keychain |
| [React Native](../../../examples/mobile/react-native/README.md) | Android and iOS (Expo) | expo-auth-session, expo-secure-store |
| [Flutter](../../../examples/mobile/flutter/README.md) | Android and iOS | flutter_appauth, flutter_secure_storage |

The mobile apps sign in through the system browser with code + PKCE and a public client, keep tokens in the Keychain
or Keystore and renew them, and call `GET /orders/{id}/actions` to enable the actions Nexid allows. See
[Configuring mobile and native apps](../applications/native-apps.md).

The browser SPAs have two more examples that show how to handle **token expiry**: [Angular](../../../examples/angular/README.md)
(port 7403) and [React](../../../examples/react/README.md) (port 7503). See
[Configuring single-page applications](../applications/single-page-apps.md).

**Prerequisites**

* A running local stack: [Aspire](aspire.md) or [Docker Compose](docker-compose.md), reachable at
  `http://localhost:8080`, with the development bootstrap administrator.
* Python 3.10 or later for the seed script (standard library only).
* The SDK of each stack you want to run:
  * .NET 10;
  * Node.js 22.12 or later;
  * Java 21 with Maven;
  * Python 3.12;
  * PHP 8.3 with Composer 2 (extensions `curl` and `openssl`, plus `ldap` for the LDAP client);
  * Go 1.24 or later;
  * Rust 1.88 or later (the Rust SAML SP also needs libxmlsec1).
* For the mobile apps:
  * Android Studio with JDK 17 (AGP 9.2);
  * Xcode 16 with XcodeGen;
  * Node.js for React Native (Expo SDK 58);
  * Flutter 3.27 or later.

**Procedure**

1. Seed the tenant. The script signs in as the bootstrap administrator, creates the users, groups, applications and
   authorization data, and writes the client ids and secrets to `examples/.env` (mode 600):

   ```bash
   python3 examples/seed/seed.py                          # Aspire
   python3 examples/seed/seed.py --ldap-url ldap://localhost:389   # Docker Compose
   ```

2. Start one of the Orders APIs, for example the .NET one:

   ```bash
   dotnet run --project examples/dotnet/Nexid.Examples.OrdersApi    # http://localhost:7002
   ```

3. Start a client and sign in as `alice@acme.test`, `bob@acme.test` or `carol@acme.test` with the password
   `Examples-Pa55phrase!`:

   ```bash
   dotnet run --project examples/dotnet/Nexid.Examples.OidcWebApp   # http://localhost:7001
   ```

   Each stack's README lists every example with its port and command: [.NET](../../../examples/dotnet/README.md),
   [Node.js](../../../examples/node/README.md), [Java](../../../examples/java/README.md),
   [Python](../../../examples/python/README.md), [PHP](../../../examples/php/README.md), [Go](../../../examples/go/README.md),
   [Rust](../../../examples/rust/README.md), the browser SPAs [Angular](../../../examples/angular/README.md)
   and [React](../../../examples/react/README.md), and the [mobile apps](../../../examples/mobile/README.md).

**Verification**

Sign in as alice and approve order `o-1001` (2 500): it succeeds. Approving `o-1002` (25 000) is refused by the ABAC
approval limit, and bob may not approve anything. The authorization console example prints the whole decision matrix:

```bash
dotnet run --project examples/dotnet/Nexid.Examples.AuthzConsole
```

## How the examples are wired

* **One `.env`.** Every example reads `examples/.env`; environment variables override it. Re-running the seed keeps the
  existing secrets (Nexid shows a secret only once) and creates only what is missing; `--rotate-secrets` issues new ones.
* **Ports.** .NET 70xx, Node 71xx, Java 72xx, Python 73xx, PHP 76xx, Go 77xx, Rust 78xx: web app 01, API 02, SPA/Blazor 03, SAML SP 04. The
  Angular and React SPAs use 7403 and 7503. The seed registers exactly these redirect, post-logout, ACS and reply URLs,
  and the Orders APIs allow CORS from the three SPA origins.
* **Seven interchangeable APIs.** The .NET, NestJS, Spring, FastAPI, PHP, Go and Rust Orders APIs have the same routes
  and rules. Set `ORDERS_API_URL` to point a client at another one. `GET /orders/{id}/actions` answers, in one AuthZEN
  batch, which of `read`, `approve` and `export` the caller may do. The mobile apps use it, because a public client
  must not hold the `authz.check` scope.
* **Mobile apps** use the public client "Examples · Mobile", with one private-use redirect scheme per app
  (`com.nexid.examples.<app>:/oauth2redirect`). `examples/mobile/configure.py` writes each app's settings from
  `examples/.env`. On Android, `adb reverse tcp:8080 tcp:8080` makes `localhost` reach the stack.
* **Plain HTTP** is accepted only because the issuer is a loopback address. Every example refuses it for any other issuer.

## Troubleshooting

| Symptom | Cause | Fix |
|---|---|---|
| `NEXID_… is not set` | the seed has not run, or the example cannot find `examples/.env` | run the seed; run the example from the repository or `examples/` directory |
| Seed fails with `401` at sign-in | different bootstrap credentials | pass `--admin-email` and `--admin-password` |
| API answers `401 Client … may not call this API` | the token comes from a client not in `ORDERS_API_ALLOWED_CLIENTS` | re-run the seed after adding clients; user tokens have no audience, so APIs check `client_id` |
| LDAP connection refused | Aspire publishes LDAP on 3389, Compose on 389 | set `NEXID_LDAP_URL` or re-seed with `--ldap-url` |
| RADIUS: no answer | the request does not come from a registered NAS address | the seed registers `127.0.0.1` and `172.16.0.0/12`; add yours with `--radius-nas` |
| SPA: token request blocked by CORS | Nexid sends no CORS headers | run the SPA through its dev server (Vite or `ng serve`), which proxies `/nexid/*` to the issuer (see [Configuring single-page applications](../applications/single-page-apps.md#reaching-nexid-from-the-browser)) |
| SPA: *Your sign-in session has ended* after an hour | the Nexid session reached its idle timeout; refreshing tokens is not activity | expected; see [Token lifetimes](../applications/single-page-apps.md#token-lifetimes-and-the-end-of-a-session) |
| Kerberos example falls back to the login page | the browser sent no ticket | see [Kerberos](../server/kerberos.md); the example needs a realm configured in the tenant |
