import { webauthnSupported } from './webauthn-supported';

export async function platformAuthenticatorAvailable(): Promise<boolean> {
  try {
    return webauthnSupported() && (await PublicKeyCredential.isUserVerifyingPlatformAuthenticatorAvailable());
  } catch {
    return false;
  }
}
