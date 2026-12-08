import { AuthorizationScope } from './authorization-scope';

export const AUTHORIZATION_SCOPES: AuthorizationScope[] = [
  'authz.check',
  'authz.read',
  'authz.admin',
  'authz.entitlements',
  'biometrics.read',
  'biometrics.enroll',
  'biometrics.verify',
  'biometrics.identify',
  'biometrics.admin',
];
