import { Security } from './security.security';

export interface LinkedAccounts {
  links: Security['externalLogins'];
  availableProviders: Security['availableProviders'];
}
