import { EnvironmentConfig } from './environment-config';
import { EXAMPLE_VALUES } from './example-values';

/** Production build: the console is served by the Nexid gateway, so every link is same-origin. */
export const environment: EnvironmentConfig = {
  production: true,
  apiBaseUrl: '',
  issuerUrl: '',
  i18nBaseUrl: '/i18n',
  examples: EXAMPLE_VALUES,
};
