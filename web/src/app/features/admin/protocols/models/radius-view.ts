import { RadiusClientRow } from './radius-client-row';

export interface RadiusView {
  host: string;
  authenticationPort: number;
  supportedMethods: string[];
  clients: RadiusClientRow[];
}
