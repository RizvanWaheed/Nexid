import { AttributeMap } from './ldap.attribute-map';

export interface Connector {
  id: string;
  name: string;
  host: string;
  port: number;
  useSsl: boolean;
  isActiveDirectory: boolean;
  bindDn: string;
  baseDn: string;
  userFilter: string;
  loginAttribute: string;
  attributeMap: AttributeMap;
  jitProvisioning: boolean;
  syncGroups: boolean;
  deprovisionMissing: boolean;
  syncIntervalMinutes: number;
  enabled: boolean;
  lastSyncAt: string | null;
  lastSyncSucceeded: boolean | null;
  lastSyncMessage: string | null;
  hasBindPassword: boolean;
  users: number;
}
