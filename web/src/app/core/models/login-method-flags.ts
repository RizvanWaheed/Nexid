export const LOGIN_METHOD_FLAGS = {
  Password: 1,
  Passkey: 2,
  Social: 4,
  Ldap: 8,
  Federation: 16,
  Kerberos: 32,
  Biometric: 64,
  EmailLink: 128,
} as const;
