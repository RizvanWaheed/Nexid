import { KerberosUserMapping } from './kerberos.user-mapping';

export interface KerberosRealm {
  id: string;
  realm: string;
  userMapping: KerberosUserMapping;
  emailDomain: string | null;
  enabled: boolean;
  createdAt: string;
}
