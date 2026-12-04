import { EnvironmentConfig } from './environment-config';
import { EXAMPLE_VALUES } from './example-values';

/**
 * `ng serve`: the dev server (http://localhost:4200) proxies /api, /connect, /.well-known, /saml and /wsfed to the gateway
 * (proxy.conf.json), so links stay relative here too. Set the URLs to call a gateway directly (it must then allow CORS).
 */
export const environment: EnvironmentConfig = {
  production: false,
  apiBaseUrl: '',
  issuerUrl: '',
  i18nBaseUrl: '/i18n',
  examples: EXAMPLE_VALUES,
};
