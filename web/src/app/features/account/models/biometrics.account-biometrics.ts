import { AccountBiometric } from './biometrics.account-biometric';

export interface AccountBiometrics {
  enabled: boolean;
  selfEnrollment: boolean;
  usableForSignIn: boolean;
  usableForMfa: boolean;
  modalities: AccountBiometric[];
}
