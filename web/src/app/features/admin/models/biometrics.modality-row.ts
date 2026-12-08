import { BiometricCapabilities } from './biometrics.capabilities';
import { BiometricStats } from './biometrics.stats';

export interface BiometricModalityRow {
  slug: string;
  capabilities: BiometricCapabilities | null;
  stats: BiometricStats | null;
}
