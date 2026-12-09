/** How the browser captures one biometric modality. */
export interface BiometricModalityInfo {
  slug: string;
  label: string;
  /** Captured with the device camera (otherwise from a scanner, as image files). */
  camera: boolean;
  /** Front ("user") or rear ("environment") camera. */
  facing: 'user' | 'environment';
  /** Frames grabbed per capture (gait needs a short sequence). */
  frames: number;
  /** Shown under the capture area. */
  hint: string;
}
