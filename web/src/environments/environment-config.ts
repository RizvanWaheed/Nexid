import { EnvironmentExamples } from './environment-examples';

/** Build-time configuration of the web console (`environment.ts`, replaced by `environment.development.ts` in development). */
export interface EnvironmentConfig {
  /** True in the production build (`environment.ts`), false in `environment.development.ts`. */
  readonly production: boolean;
  /** Origin of the Nexid gateway's `/api`. Empty: the console is served by the gateway itself (same origin). */
  readonly apiBaseUrl: string;
  /** Public issuer of OIDC, OAuth, SAML and WS-Federation. Empty: the console's own origin. */
  readonly issuerUrl: string;
  /** Where the translation catalogs `{locale}.json` are served. */
  readonly i18nBaseUrl: string;
  /** Placeholder values of the admin console's input fields (`example-values.ts`). */
  readonly examples: EnvironmentExamples;
}
