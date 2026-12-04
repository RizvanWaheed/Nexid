/** A sign-in button on the hosted login page: social/OIDC federation or a SAML identity provider. */
export interface LoginProvider {
  id: string;
  displayName: string;
  kind: string;
  /** Server route that starts the redirect (append tenant and returnUrl). */
  startPath: string;
}
