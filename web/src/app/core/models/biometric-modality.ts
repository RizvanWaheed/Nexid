import { BIOMETRIC_MODALITIES } from './biometric-modalities';
import { BiometricModalityInfo } from './biometric-modality-info';

/** Capture traits of a modality slug (face, fingerprint, …). */
export function biometricModality(slug: string): BiometricModalityInfo {
  return (
    BIOMETRIC_MODALITIES.find(m => m.slug === slug) ?? {
      slug,
      label: slug,
      camera: false,
      facing: 'environment',
      frames: 1,
      hint: '',
    }
  );
}
