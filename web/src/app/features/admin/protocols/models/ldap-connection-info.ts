export interface LdapConnectionInfo {
  host: string;
  ldapPort: number | null;
  ldapsPort: number | null;
  startTls: boolean;
  tlsRequiredForBind: boolean;
  baseDn: string;
  usersDn: string;
  groupsDn: string;
  userDnTemplate: string;
  userFilter: string;
  groupFilter: string;
  mfaHint: string;
}
