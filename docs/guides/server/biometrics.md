---
title: Configuring biometrics
summary: Learn how to run the biometric services, enable biometric sign-in (primary, MFA, identify-only) and integrate applications with the biometric API.
category: Server
order: 15
---

# Configuring biometrics

Nexid recognises people by face, fingerprint, iris, palm print, retina, finger vein, palm vein, hand geometry, ear and
gait. Users can sign in with a biometric, use one as a second factor, or — on supervised devices — be identified by a
biometric alone. Applications register people and enroll, verify (1:1) and identify (1:N) them through the biometric API.

## Services

| Module | Service | Does |
|---|---|---|
| `biometric` | `src/Services/Auth.Biometric` | The organisation's biometric login policy and sign-in options, self-service enrollment (relayed to the modality services) and the biometric factors shown to the session service. |
| `bio-subjects` | `src/Services/Bio.Subjects` | The registry of biometric subjects (people) of each organisation. A subject linked to a user is that user's biometric identity (its id is the user id). |
| `bio-face`, `bio-fingerprint`, `bio-iris`, `bio-palm-print`, `bio-retina`, `bio-finger-vein`, `bio-palm-vein`, `bio-hand-geometry`, `bio-ear`, `bio-gait` | `src/Services/Bio.<Modality>` | One service per modality: quality and liveness checks, template extraction, encrypted template storage, 1:1 and 1:N matching, template CRUD — and **its own sign-in endpoints** (`/api/auth/biometric/<modality>/sign-in`, `/mfa`, `/identify`). |

They run on the identity building blocks: same database (schemas `biometric`, `bio_subjects`, `bio_<modality>`, or table
prefixes on MySQL and Oracle), same outbox event bus, same context tokens and tenancy, same audit trail. Every module
brings `bio-subjects`. Deploy what you need:

```bash
COMPOSE_PROFILES=postgres,biometric,bio-face docker compose up        # face sign-in only
COMPOSE_PROFILES=postgres,biometrics docker compose up                # every biometric module
aspire run --project src/Aspire/Nexid.AppHost -- --Nexid:Modules=biometric,bio-face,bio-fingerprint
```

`Nexid:Modules=biometrics` selects every biometric module (Aspire, Compose, Swarm `select-modules.py`, Helm and
Kustomize). In Aspire, `--Nexid:Biometrics=false` turns them all off.

```mermaid
flowchart LR
    B[Browser: login, MFA, account pages] -->|/api/auth/biometric/&lt;modality&gt;/**<br/>/api/auth/biometric/options<br/>/api/account/biometrics/**| G[Gateway]
    A[Application back end] -->|/v1/biometrics/**<br/>Bearer token, audience nexid-biometrics| G
    C[Admin console] -->|/api/admin/biometrics/**| G
    G --> BIO[biometric]
    G --> S[bio-subjects]
    G --> M[bio-face · bio-fingerprint · …]
    BIO -->|enrollment relay| S
    BIO -->|enrollment relay| M
    M -->|internal/login-options| BIO
    M -->|sign-in assertion| SES
    S -- BiometricSubjectRegistered / StatusChanged / Deleted --> M
    M -- BiometricEnrolled / Removed --> BIO
    BIO -- FactorEnrolled / FactorRemoved --> SES[session]
```

## Models

The face service uses SCRFD (detection), ArcFace (recognition) and MiniFASNet (passive liveness) on ONNX Runtime;
fingerprint uses SourceAFIS and needs no model. The other modalities run a configurable ONNX embedding model. **Models
are not shipped.** Put the `.onnx` files in `src/Services/Bio.<Modality>/Nexid.Bio.<Modality>.Api/models/` before you
build the image (each folder's `README.md` names the files and their licences), or mount a directory at `/app/models`.
A modality without its model starts, reports itself unavailable (`available: false` in its capabilities and in Admin →
Biometrics) and refuses captures with `503`.

Each modality is configured under `Nexid:Biometrics` (`Policy`, `Engine`, `Imaging`, `Gallery`, `TemplateProtection`,
`Api`); the defaults are in its `appsettings.json`.

## Template keys

Templates are encrypted with AES-256-GCM. The associated data binds each template to its organisation, subject,
modality, finger/eye/hand and algorithm, so a template copied to another row, subject or organisation does not decrypt.
**Each modality service has its own keyring**; never share a key between services.

| Platform | Where the key comes from |
|---|---|
| Development (Aspire, Compose) | `appsettings.Development.json` of each modality service (a public development key). |
| Swarm | Docker secret `nexid_bio_<modality>_key_<id>`, loaded by `swarm-entrypoint.sh` from `BIO_TEMPLATE_KEY_FILE` and `BIO_TEMPLATE_KEY_ID`. |
| Kubernetes | Secret `nexid-biometric-keys` (key = modality slug), used as key id `k1`. |
| Anything else | `Nexid__Biometrics__TemplateProtection__ActiveKeyId` and `Nexid__Biometrics__TemplateProtection__Keys__<id>` (base64, 32 bytes). |

```bash
openssl rand -base64 32 | docker secret create nexid_bio_face_key_2026a -
```

**Rotation.** Add the new key and make it active, keep the old one (Swarm: `BIO_TEMPLATE_PREVIOUS_KEYS_FILE` with lines
`<id>=<base64>`; Kubernetes: `extraEnv`) and restart the modality. The key belongs to the service, not to an
organisation, so each modality re-encrypts the templates of **every** organisation itself: a background worker (one
replica at a time, under a database lease) re-encrypts templates still on an older key every
`Nexid:Biometrics:TemplateProtection:RewrapInterval` (default `00:10:00`; `00:00:00` turns it off). Each template stays
bound to its own organisation, subject and position. An organisation's administrator can also re-encrypt their own
organisation at once: Admin → Biometrics → *Re-encrypt*, or `POST /api/admin/biometrics/<modality>/keys/rewrap?batchSize=500`
until `remaining` is `0`. Remove the old key once no template uses it (the worker logs any template it cannot decrypt).

## Biometric sign-in

Admin → **Biometric sign-in** sets the organisation's policy. It is off until enabled.

| Setting | Effect |
|---|---|
| Modalities | Which biometrics users may enroll and use (only deployed modalities are listed). |
| User name + biometric (1:1) | First factor: the user types a user name, then presents the biometric (`POST /api/auth/biometric/<modality>/sign-in`). |
| Biometric as the second factor | After a password, LDAP, social or SAML sign-in the MFA page offers each enrolled biometric (`biometric:<modality>`). |
| Biometric alone (1:N) | First factor without a user name (`/identify`). The best candidate must be a user and beat the next one by the *margin*; otherwise sign-in is refused. Use it on shared, supervised devices. |
| Liveness | Refuse matches whose capture carried no liveness score where the modality has a detector (face). |
| Self-service enrollment | Users enroll from Account → Security; otherwise administrators enroll at a supervised station (Admin → Biometric subjects). |

Every modality service signs users in itself, so each one has the same three endpoints under its own prefix:

| Endpoint | Body (multipart) | Result |
|---|---|---|
| `POST /api/auth/biometric/<modality>/sign-in` | `login`, `images` | First-factor assertion (user name + biometric, 1:1) |
| `POST /api/auth/biometric/<modality>/mfa` | `pendingToken`, `images` | Second-factor assertion for a pending sign-in or a step-up |
| `POST /api/auth/biometric/<modality>/identify` | `images` | First-factor assertion for the one user the 1:N search finds |

Pass the returned `assertion` to `POST /api/session/establish` (or continue the pending sign-in), exactly as with a
password or passkey. Each service reads the organisation's policy from the biometric service on every attempt
(`/internal/login-options`); when that service is not deployed or does not answer, biometric sign-in is refused.
`GET /api/auth/biometric/options` tells a login page what to offer.

How it fits the sign-in protocol:

* Biometrics are *something you are*. A modality service asserts `amr` `bio` plus its own RFC 8176 value where one
  exists (`bio-face` → `face`, `bio-fingerprint` → `fpt`, `bio-iris` → `iris`, `bio-retina` → `retina`), at stage
  **First** (primary, identify-only) or **Second** (MFA) — never a complete sign-in on its own. The session service
  rejects a modality asserting any other modality's `amr`.
* After a biometric first factor, the session service asks for a second factor **of another kind** (passkey,
  authenticator app) when the user has one; it never offers another biometric.
* First-factor failures all answer `401 invalid_biometric` with the same message (unknown user, not enrolled, no match,
  poor capture, lockout) so the endpoint cannot be used to learn who is enrolled. The reason is in the audit log
  (`user.login.failed`, `data.method = biometric`).
* Each modality locks a subject out after `Policy:MaxFailedVerifications` failures within `Policy:LockoutWindow`.
* An application allows biometric sign-in with the **Biometric** login method (`LoginMethodsDomain.Biometric`). New
  applications allow every method; applications saved before 1.6 keep their list, so tick *Biometric* where wanted.
* Adding a biometric when another is already enrolled, and removing one, need a second factor in the session
  (`step_up_required`). An administrator's **MFA reset** deletes the user's biometric subject, and so every template.
* Disabling a user suspends their subject in every modality; erasing a user (privacy) deletes it.

## Biometric API for applications

Applications call `/v1/biometrics/**` with Nexid access tokens. Create an OAuth application of kind *Machine* (or use a
user's token) and allow the scopes under **Biometric API (audience nexid-biometrics)**:

| Scope | Allows |
|---|---|
| `biometrics.read` | Read subjects, capabilities and template metadata |
| `biometrics.enroll` | Register subjects, enroll, delete a template |
| `biometrics.verify` | 1:1 verification |
| `biometrics.identify` | 1:N identification |
| `biometrics.admin` | All of the above, plus suspend, delete and erase |

| Route | Service |
|---|---|
| `POST /v1/biometrics/subjects` · `GET /v1/biometrics/subjects[/{id}]` · `GET /v1/biometrics/subjects/lookup?externalId=` · `PATCH /v1/biometrics/subjects/{id}[/status]` · `DELETE /v1/biometrics/subjects/{id}` · `GET /v1/biometrics/subjects/{id}/templates` | `bio-subjects` |
| `GET /v1/biometrics/modalities` | `bio-subjects` (capabilities of every modality) |
| `GET /v1/biometrics/<modality>/capabilities` · `POST …/subjects/{id}/enrollments` · `POST …/subjects/{id}/verifications` · `POST …/identifications` · `GET …/subjects/{id}/templates` · `DELETE …/subjects/{id}/templates/{templateId}` · `DELETE …/subjects/{id}` | `bio-<modality>` |

Captures are `multipart/form-data`: `images` (1–32 JPEG, PNG, BMP or WebP files, 10 MB each), `position`
(finger, eye, hand or ear where required), `source` (`Camera`, `Scanner`, `Upload`, `Video`). Ready-made clients for
13 platforms are in [`examples/biometrics`](../../../examples/biometrics/README.md).

**Upload size.** The gateway accepts request bodies up to Kestrel's default of 30 MB, and the ingress example
(`nginx.ingress.kubernetes.io/proxy-body-size`) 8 MB. Raise them for many-frame captures (gait sends up to 32 frames).

## Privacy and audit

* Images are processed in memory and never stored; only encrypted templates are. Data-subject exports list template
  metadata (modality, position, quality, date), never template data.
* Every enrollment, verification, identification, deletion and key rotation is in the audit log as
  `biometric.<operation>` with the actor (`user:`, `client:` or `service:`), decision, score and threshold.
* Metrics: meter `Nexid.Biometrics` (operations by modality and outcome, durations).
