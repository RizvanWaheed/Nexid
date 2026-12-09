/** An organisation's rules for backchannel authentication (OpenID Connect CIBA). */
export interface CibaPolicy {
  enabled: boolean;
  push: boolean;
  email: boolean;
  sms: boolean;
  account: boolean;
  requireBindingMessage: boolean;
  defaultExpirySeconds: number;
  /** Installation settings (`Nexid:OAuth:Ciba`), read-only here. */
  installationEnabled: boolean;
  maxExpirySeconds: number;
  interval: number;
  maxPendingPerUser: number;
  endpoint: string;
}
