---
title: Configuring mobile and native apps
summary: Register an Android, iOS, React Native or Flutter app as a public Native client, sign in through the system browser with PKCE and a private-use or claimed HTTPS redirect, store and renew tokens safely, and ask your API what the user may do.
category: Applications
order: 2
---

# Configuring mobile and native apps

A mobile or desktop app runs on the user's device, so it cannot keep a secret. It signs in with Nexid as a **public
Native client**, following RFC 8252 (OAuth 2.0 for Native Apps) and the OAuth 2.0 Security BCP:

* The sign-in page opens in the **system browser**: Custom Tabs on Android, ASWebAuthenticationSession on iOS. Never
  use an embedded WebView. The app never sees the password, and the browser's Nexid session gives single sign-on across
  apps and websites.
* The flow is **authorization code with PKCE (S256)**. Nexid requires PKCE from every client.
* The redirect URI is **app-specific**: a private-use URI scheme, or better, a claimed HTTPS link.
* Tokens are kept in the **Keychain or the Android Keystore** and renewed with **rotating refresh tokens**.

The [mobile examples](../../../examples/mobile/README.md) implement all of this in Java, Kotlin, Swift, React Native
and Flutter.

## Register the app

In the admin console, open **Applications**, choose **Register application** and select **Native / mobile /
device**. Then set:

| Setting | Value |
|---|---|
| Client kind | **Native**, chosen by the application type. It is public: Nexid issues no secret, and the token endpoint accepts `client_id` in the form. |
| Redirect URIs | `com.example.orders:/oauth2redirect` (private-use scheme), or `https://app.example.com/oauth2redirect` (Android App Link or iOS Universal Link). Loopback (`http://127.0.0.1:{port}/callback`) suits desktop apps. |
| Post-logout redirect URIs | `com.example.orders:/logout`, or the HTTPS equivalent |
| Allow refresh tokens | On. The app requests `offline_access`. |
| Authorization scopes | `authz.entitlements`, if the app shows the user's roles and permissions (admin API `PUT /api/admin/apps/{id}/oauth`, `authorizationScopes`) |

For a Native client, Nexid accepts any non-HTTP scheme as a redirect URI. For every other client type, plain HTTP is
accepted only for loopback addresses. Choose a scheme in reverse-DNS form for a domain you control, and give every app
its own scheme, so that two apps on one device never receive each other's redirects.

> [!TIP]
> Claimed HTTPS redirects (App Links, Universal Links) are the strongest choice, because no other app can register the
> same link. They need `/.well-known/assetlinks.json` and `apple-app-site-association` on your domain.

## Sign in

1. Fetch `{issuer}/.well-known/openid-configuration`.
2. Generate `state`, `nonce` and a PKCE `code_verifier`. Open the authorization endpoint in the system browser with
   `response_type=code`, `code_challenge` (S256), `redirect_uri` and the scopes, for example
   `openid profile email offline_access`.
3. On the redirect, check `state`, then exchange the code at the token endpoint. Send `client_id`, `code`,
   `redirect_uri` and `code_verifier`, and no secret.
4. Check the ID token: `iss`, `aud` (your client id), `azp` when there are several audiences, `exp` and `nonce`. It came
   directly from the token endpoint over TLS, so OpenID Connect Core §3.1.3.7 allows the app to skip the signature
   check. AppAuth (Android, iOS, Flutter) and the examples' own code do these checks.

Use the browser's shared session (AppAuth's default, or `preferEphemeralSession: false` on iOS). The user is then
already signed in when they open the app after signing in on the web, and the reverse.

## Store and renew tokens

| Platform | Storage |
|---|---|
| iOS | Keychain item with `kSecAttrAccessibleAfterFirstUnlockThisDeviceOnly`: not in backups, not synced to other devices |
| Android | AES-GCM key in the Android Keystore (hardware-backed where available), with the ciphertext in private preferences and `allowBackup="false"` |
| React Native | `expo-secure-store`, or `react-native-keychain` |
| Flutter | `flutter_secure_storage` |

Renew the access token shortly before it expires; the examples renew within 60 seconds of expiry, before an API call.
Nexid **rotates refresh tokens**: each renewal returns a new refresh token, and the old one stops working. So:

* **Run one renewal at a time** and let other callers wait for it. AppAuth queues callers; the examples use a mutex or
  a shared promise or task.
* **Save the new refresh token at once**, before you use the new access token.
* After a **401** from your API, renew once and retry once.
* **`invalid_grant`** means the Nexid session ended: the user signed out, an administrator revoked it, it timed out,
  the account was disabled, or the user lost access to the application. Delete the stored tokens and ask the user to
  sign in again. Refreshing tokens does not count as activity for the Nexid idle timeout.

To ask for Face ID or a fingerprint before the refresh token is used, add `.userPresence` access control to the
Keychain item, or `setUserAuthenticationRequired(true)` to the Keystore key.

## Sign out

1. Revoke the refresh token at `revocation_endpoint` (RFC 7009). Send `token`, `token_type_hint=refresh_token` and
   `client_id`.
2. Delete the stored tokens.
3. Open the `end_session_endpoint` in the system browser with `id_token_hint`, `post_logout_redirect_uri` and
   `client_id`. This ends the browser's Nexid session, which the other apps and websites share.

## Ask your API what the user may do

A public client must not hold the `authz.check` scope, because anyone who extracts it from the app could ask Nexid
about any user. Let your API decide instead.

The examples' Orders APIs offer `GET /orders/{id}/actions`. The API asks Nexid Authorization in one AuthZEN batch
(`POST /access/v1/evaluations`) with its own client-credentials token, and answers:

```json
{
  "order": "o-1001",
  "actions": [
    { "name": "read", "allowed": true, "decisionId": "…", "obligations": [] },
    { "name": "approve", "allowed": true, "decisionId": "…", "obligations": [] },
    { "name": "export", "allowed": true, "decisionId": "…", "obligations": ["watermark"] }
  ]
}
```

The app enables its buttons from this answer. The answer is only a hint: the API decides again when the action is
called.

For coarse checks, such as showing a menu, the `authz.entitlements` scope puts the user's roles and permissions in the
access token. The API's `GET /me` returns them too.

## Local development

* The ID token's `iss` must be the address Nexid calls itself (`Nexid:PublicOrigin`, `http://localhost:8080` locally).
  So the app must reach Nexid at that same address.
* **Android emulator or USB device:** `adb reverse tcp:8080 tcp:8080`, and the same for your API's port. Allow cleartext
  traffic only for `localhost`, in the network security configuration.
* **iOS simulator:** `localhost` is the Mac. Allow plain HTTP only through `NSAllowsLocalNetworking`.
* **Physical devices and anything shared:** use an HTTPS issuer (`Nexid:PublicOrigin`) that the device can reach.

## Related pages

* [Configuring single-page applications](single-page-apps.md)
* [Client examples](../getting-started/client-examples.md)
* [Securing applications](../../books/securing-apps.md)
