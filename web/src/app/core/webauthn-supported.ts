/**
 * WebAuthn ceremonies. The server sends Fido2NetLib options with base64url-encoded binary fields;
 * these helpers convert to/from ArrayBuffers for navigator.credentials.
 */

export function webauthnSupported(): boolean {
  return typeof window !== 'undefined' && !!window.PublicKeyCredential && !!navigator.credentials;
}
