import { LdapServiceAccount } from './ldap-service-account';
import { LdapConnectionInfo } from './ldap-connection-info';

export interface LdapAppView {
  applicationId: string;
  settings: { organization: string; releasedAttributes: string[]; usersCanSearch: boolean };
  serviceAccounts: LdapServiceAccount[];
  connection: LdapConnectionInfo;
  availableAttributes: string[];
}
