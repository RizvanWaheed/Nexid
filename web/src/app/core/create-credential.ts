import { Descriptor } from './models/webauthn-descriptor';
import { tk } from './i18n';
import { fromB64url } from './from-b64url';
import { toB64url } from './to-b64url';
import { compact } from './compact';

export async function createCredential(serverOptions: Record<string, any>): Promise<unknown> {
  const o = compact(serverOptions);
  const publicKey: PublicKeyCredentialCreationOptions = {
    rp: o['rp'],
    user: { ...o['user'], id: fromB64url(o['user'].id) },
    challenge: fromB64url(o['challenge']),
    pubKeyCredParams: o['pubKeyCredParams'],
    timeout: o['timeout'],
    attestation: o['attestation'],
    authenticatorSelection: o['authenticatorSelection'],
    excludeCredentials: ((o['excludeCredentials'] ?? []) as Descriptor[]).map(d => ({ ...d, id: fromB64url(d.id) })),
    extensions: o['extensions'],
  };

  const credential = (await navigator.credentials.create({ publicKey })) as PublicKeyCredential | null;
  if (!credential) throw new Error(tk('No credential was created.'));
  const response = credential.response as AuthenticatorAttestationResponse;
  return {
    id: credential.id,
    rawId: toB64url(credential.rawId),
    type: credential.type,
    response: {
      attestationObject: toB64url(response.attestationObject),
      clientDataJSON: toB64url(response.clientDataJSON),
      transports: typeof response.getTransports === 'function' ? response.getTransports() : [],
    },
    clientExtensionResults: credential.getClientExtensionResults(),
  };
}
