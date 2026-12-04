/** WebAuthn ceremony started by the Passkey service. */
export interface CeremonyOptions {
  flowId: string;
  options: Record<string, unknown>;
}
