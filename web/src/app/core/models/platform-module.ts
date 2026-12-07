/** A Nexid module and whether this installation runs it (GET /api/platform/modules, Nexid:Modules on the server). */
export interface PlatformModule {
  /** Module name: gateway, totp, saml, authz-rbac… (the Compose profile and Nexid:Modules entry). */
  name: string;
  kind: 'Core' | 'SignIn' | 'Protocol' | 'Platform' | 'Authorization';
  title: string;
  /** Core modules always run. */
  core: boolean;
  deployed: boolean;
  /** Modules that are deployed with this one (oidc → oauth, authz-* → authz-decision). */
  requires: string[];
}
