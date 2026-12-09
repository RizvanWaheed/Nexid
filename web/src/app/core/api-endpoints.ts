import { environment } from '../../environments/environment';

const api = `${environment.apiBaseUrl}/api`;
const account = `${api}/account`;
const admin = `${api}/admin`;
const auth = `${api}/auth`;
const issuer = environment.issuerUrl;

/**
 * Every server link the console uses, built from the environment's base URLs. Components never hard-code a path:
 * `this.api.get(API.admin.user(id))`. Static endpoints are strings, endpoints with path parameters are functions;
 * query strings are added by the caller.
 */
export const API = {
  /** Prefixes the HTTP interceptor and the return-URL check match on. */
  prefixes: {
    api,
    admin,
    auth,
    onboarding: `${api}/onboarding`,
  },

  /** Path prefixes of server routes (not SPA routes): a return URL starting with one needs a full navigation. */
  serverPathPrefixes: ['/api/', '/connect/', '/saml/', '/wsfed/'],

  account: {
    me: `${account}/me`,
    accessRequests: `${account}/access-requests`,
    biometrics: `${account}/biometrics`,
    /** Enroll (POST multipart) or remove (DELETE) one modality. */
    biometric: (modality: string) => `${account}/biometrics/${modality}`,
    accessRequestCancel: (id: string) => `${account}/access-requests/${id}/cancel`,
    approvals: `${account}/approvals`,
    approval: (id: string) => `${account}/approvals/${id}`,
    /** CIBA: applications (agents) asking the user's approval, and the user's own user_code. */
    agentApprovals: `${account}/agent-approvals`,
    agentApproval: (id: string) => `${account}/agent-approvals/${id}`,
    agentApprovalUserCode: `${account}/agent-approvals/user-code`,
    catalog: `${account}/catalog`,
    entitlements: `${account}/entitlements`,
    externalLogins: `${account}/external-logins`,
    externalLogin: (id: string) => `${account}/external-logins/${id}`,
    recoveryCodes: `${account}/mfa/recovery-codes`,
    totp: `${account}/mfa/totp`,
    totpSetup: `${account}/mfa/totp/setup`,
    totpEnable: `${account}/mfa/totp/enable`,
    passkeys: `${account}/passkeys`,
    passkeyOptions: `${account}/passkeys/options`,
    passkey: (id: string) => `${account}/passkeys/${id}`,
    password: `${account}/password`,
    privacyExport: `${account}/privacy/export`,
    privacyRequests: `${account}/privacy/requests`,
    reviews: `${account}/reviews`,
    reviewItem: (id: string) => `${account}/reviews/items/${id}`,
    sessions: `${account}/sessions`,
    session: (id: string) => `${account}/sessions/${id}`,
    revokeOtherSessions: `${account}/sessions/revoke-others`,
    /** E-mail, SMS and push second factors. */
    otp: `${account}/otp`,
    otpEmail: `${account}/otp/email`,
    otpSms: `${account}/otp/sms`,
    otpSmsConfirm: `${account}/otp/sms/confirm`,
    otpPushActivations: `${account}/otp/push/activations`,
    otpPushDevice: (id: string) => `${account}/otp/push/devices/${id}`,
    /** OpenID Connect applications the user approved; DELETE revokes the grant and its tokens. */
    connectedApps: `${account}/connected-apps`,
    connectedApp: (clientId: string) => `${account}/connected-apps/${encodeURIComponent(clientId)}`,
    /** Per-purpose consent: GET choices, PUT { choices, source }. */
    consents: `${account}/privacy/consents`,
    consentsPending: `${account}/privacy/consents/pending`,
  },

  admin: {
    accessRequests: `${admin}/access-requests`,
    accessRequestDecision: (id: string) => `${admin}/access-requests/${id}/decision`,

    apps: `${admin}/apps`,
    app: (id: string) => `${admin}/apps/${id}`,
    appAssignments: (id: string) => `${admin}/apps/${id}/assignments`,
    appClaims: (id: string) => `${admin}/apps/${id}/claims`,
    appPolicy: (id: string) => `${admin}/apps/${id}/policy`,
    appRoles: (id: string) => `${admin}/apps/${id}/roles`,
    appRole: (id: string, roleId: string) => `${admin}/apps/${id}/roles/${roleId}`,
    /** OIDC / OAuth registration of an application; `subPath` such as `/secret`. */
    appOAuth: (id: string, subPath = '') => `${admin}/apps/${id}/oauth${subPath}`,
    apiResources: `${admin}/api-resources`,
    apiResource: (id: string) => `${admin}/api-resources/${id}`,
    /** Client registration (RFC 7591/7592, client ID metadata documents): rules, initial access tokens, clients. */
    clientRegistration: `${admin}/oauth/registration`,
    registrationTokens: `${admin}/oauth/registration/tokens`,
    registrationToken: (id: string) => `${admin}/oauth/registration/tokens/${id}`,
    registeredClients: `${admin}/oauth/registration/clients`,
    registeredClient: (applicationId: string) => `${admin}/oauth/registration/clients/${applicationId}`,
    /** Backchannel authentication (OpenID Connect CIBA) rules. */
    ciba: `${admin}/oauth/ciba`,
    appSaml: (id: string, subPath = '') => `${admin}/apps/${id}/saml${subPath}`,
    appWsFed: (id: string) => `${admin}/apps/${id}/wsfed`,
    appLdap: (id: string, subPath = '') => `${admin}/apps/${id}/ldap${subPath}`,
    appRadius: (id: string, subPath = '') => `${admin}/apps/${id}/radius${subPath}`,

    audit: `${admin}/audit`,
    auditEventTypes: `${admin}/audit/event-types`,
    auditVerify: `${admin}/audit/verify`,
    auditExport: `${admin}/audit/export`,

    biometricPolicy: `${admin}/biometrics/policy`,
    biometricSubjects: `${admin}/biometrics/subjects`,
    biometricSubject: (id: string) => `${admin}/biometrics/subjects/${id}`,
    biometricSubjectTemplates: (id: string) => `${admin}/biometrics/subjects/${id}/templates`,
    /** A modality service: `subPath` such as `/capabilities`, `/stats`, `/keys/rewrap`, `/identifications`,
     *  `/subjects/{id}/enrollments`, `/subjects/{id}/verifications`, `/subjects/{id}/templates[/{templateId}]`. */
    biometricModality: (modality: string, subPath = '') => `${admin}/biometrics/${modality}${subPath}`,

    groups: `${admin}/groups`,
    group: (id: string) => `${admin}/groups/${id}`,
    groupMembers: (id: string) => `${admin}/groups/${id}/members`,
    groupMember: (id: string, userId: string) => `${admin}/groups/${id}/members/${userId}`,
    groupRoles: (id: string) => `${admin}/groups/${id}/roles`,
    groupRole: (id: string, assignmentId: string) => `${admin}/groups/${id}/roles/${assignmentId}`,

    identityProviders: `${admin}/identity-providers`,
    identityProvider: (id: string) => `${admin}/identity-providers/${id}`,
    identityProviderCallbackUri: `${admin}/identity-providers/callback-uri`,

    kerberosRealms: `${admin}/kerberos/realms`,
    kerberosRealm: (id: string) => `${admin}/kerberos/realms/${id}`,

    ldapConnections: `${admin}/ldap`,
    ldapConnection: (id: string) => `${admin}/ldap/${id}`,
    ldapConnectionSync: (id: string) => `${admin}/ldap/${id}/sync`,
    ldapConnectionTest: (id: string) => `${admin}/ldap/${id}/test`,

    privacyRequests: `${admin}/privacy/requests`,
    privacyPurposes: `${admin}/privacy/purposes`,
    privacyPurpose: (id: string) => `${admin}/privacy/purposes/${id}`,
    consentSummary: `${admin}/privacy/consents/summary`,
    /** ?userId= */
    consentHistory: `${admin}/privacy/consents`,
    privacyRequest: (id: string) => `${admin}/privacy/requests/${id}`,
    /** `complete`, `erase`, `reject` or `export`. */
    privacyRequestAction: (id: string, action: string) => `${admin}/privacy/requests/${id}/${action}`,

    /** `summary`, `entitlements`, `inactive`, … */
    report: (name: string) => `${admin}/reports/${name}`,

    reviews: `${admin}/reviews`,
    review: (id: string) => `${admin}/reviews/${id}`,
    reviewClose: (id: string) => `${admin}/reviews/${id}/close`,
    reviewItem: (itemId: string) => `${admin}/reviews/items/${itemId}`,

    samlEndpoints: `${admin}/saml/endpoints`,
    samlSigningKeyRotate: `${admin}/saml/signing-key/rotate`,
    samlIdentityProviders: `${admin}/saml/identity-providers`,
    samlIdentityProvider: (id: string) => `${admin}/saml/identity-providers/${id}`,
    samlIdentityProviderMetadata: `${admin}/saml/identity-providers/metadata`,

    scimClients: `${admin}/scim/clients`,
    scimClient: (id: string) => `${admin}/scim/clients/${id}`,
    /** `enable` or `disable`. */
    scimClientAction: (id: string, action: string) => `${admin}/scim/clients/${id}/${action}`,

    sessions: `${admin}/sessions`,
    session: (id: string) => `${admin}/sessions/${id}`,
    revokeSessions: `${admin}/sessions/revoke`,

    tenant: `${admin}/tenant`,
    /** `authorization`, `children`, `license`, `branding`, `password-policy`, … */
    tenantSection: (section: string) => `${admin}/tenant/${section}`,
    domainRoutes: `${admin}/tenant/domains`,
    domainRoute: (id: string) => `${admin}/tenant/domains/${id}`,
    domainRouteVerify: (id: string) => `${admin}/tenant/domains/${id}/verify`,

    users: `${admin}/users`,
    user: (id: string) => `${admin}/users/${id}`,
    /** `reactivate`, `suspend`, `entitlements`, `mfa/reset`, … */
    userAction: (id: string, action: string) => `${admin}/users/${id}/${action}`,
    userRoles: (id: string) => `${admin}/users/${id}/roles`,
    userRole: (id: string, assignmentId: string) => `${admin}/users/${id}/roles/${assignmentId}`,

    webhooks: `${admin}/webhooks`,
    webhook: (id: string) => `${admin}/webhooks/${id}`,
    webhookDeliveries: (id: string) => `${admin}/webhooks/${id}/deliveries`,
    webhookRotateSecret: (id: string) => `${admin}/webhooks/${id}/rotate-secret`,
    webhookTest: (id: string) => `${admin}/webhooks/${id}/test`,
    webhookDeliveryRetry: (deliveryId: string) => `${admin}/webhooks/deliveries/${deliveryId}/retry`,
  },

  auth: {
    context: `${auth}/context`,
    kerberos: `${auth}/kerberos`,
    external: (providerId: string) => `${auth}/external/${providerId}`,
    passwordVerify: `${auth}/password/verify`,
    passwordRegister: `${auth}/password/register`,
    passwordForgot: `${auth}/password/forgot`,
    passwordReset: `${auth}/password/reset`,
    passwordConfirmEmail: `${auth}/password/confirm-email`,
    passkeyOptions: `${auth}/passkey/options`,
    passkeyVerify: `${auth}/passkey/verify`,
    passkeyMfaOptions: `${auth}/passkey/mfa/options`,
    passkeyMfaVerify: `${auth}/passkey/mfa/verify`,
    totpVerify: `${auth}/totp/verify`,
    biometricOptions: `${auth}/biometric/options`,
    /** Multipart: login + images. */
    biometricSignIn: (modality: string) => `${auth}/biometric/${modality}/sign-in`,
    /** Multipart: pendingToken + images. */
    biometricMfa: (modality: string) => `${auth}/biometric/${modality}/mfa`,
    /** Multipart: images only (identify-only sign-in). */
    biometricIdentify: (modality: string) => `${auth}/biometric/${modality}/identify`,
    totpRecovery: `${auth}/totp/recovery`,
    /** Passwordless e-mail: start (link or code), verify a code, redeem a link. */
    emailStart: `${auth}/otp/email/start`,
    emailVerify: `${auth}/otp/email/verify`,
    linkRedeem: `${auth}/otp/link/redeem`,
    /** Second factor by e-mail or SMS code, or push approval. */
    otpMfaSend: `${auth}/otp/mfa/send`,
    otpMfaVerify: `${auth}/otp/mfa/verify`,
    pushStart: `${auth}/otp/mfa/push/start`,
    pushStatus: `${auth}/otp/mfa/push/status`,
    /** Home-realm discovery: where should this e-mail address sign in. */
    discover: `${auth}/discover`,
    /** Consent screen of a third-party application. */
    consent: `${auth}/consent`,
  },

  session: {
    establish: `${api}/session/establish`,
    pending: `${api}/session/pending`,
    stepUp: `${api}/session/step-up`,
    logout: `${api}/session/logout`,
  },

  /** Installation facts, public (no sign-in). */
  platform: {
    /** The modules this installation runs (Nexid:Modules): the console hides features of the others. */
    modules: `${api}/platform/modules`,
  },

  onboarding: {
    signup: `${api}/onboarding/signup`,
    slugAvailable: `${api}/onboarding/slug-available`,
    regions: `${api}/onboarding/regions`,
    referenceClient: `${api}/onboarding/reference-client`,
  },

  /** Standards endpoints of the issuer (OpenID Connect, OAuth 2.0, SAML). */
  protocol: {
    discovery: `${issuer}/.well-known/openid-configuration`,
    jwks: `${issuer}/.well-known/jwks`,
    authorize: `${issuer}/connect/authorize`,
    token: `${issuer}/connect/token`,
    userinfo: `${issuer}/connect/userinfo`,
    introspect: `${issuer}/connect/introspect`,
    endSession: `${issuer}/connect/endsession`,
    deviceAuthorization: `${issuer}/connect/device`,
    /** Where the device page posts (or GETs) the user code for verification. */
    deviceVerify: `${issuer}/connect/verify`,
    /** The console page where users confirm a device code. */
    deviceVerification: `${issuer}/device`,
    samlLogoutStart: (tenant: string) => `${issuer}/saml/${encodeURIComponent(tenant)}/slo/start`,
  },

  i18n: {
    catalog: (locale: string) => `${environment.i18nBaseUrl}/${locale}.json`,
  },
} as const;
