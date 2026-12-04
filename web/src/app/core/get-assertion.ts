import { Descriptor } from './models/webauthn-descriptor';
import { tk } from './i18n';
import { fromB64url } from './from-b64url';
import { toB64url } from './to-b64url';
import { compact } from './compact';

export async function getAssertion(serverOptions: Record<string, any>, signal?: AbortSignal): Promise<unknown> {
  const o = compact(serverOptions);
  const publicKey: PublicKeyCredentialRequestOptions = {
    challenge: fromB64url(o['challenge']),
    timeout: o['timeout'],
    rpId: o['rpId'],
    userVerification: o['userVerification'],
    allowCredentials: ((o['allowCredentials'] ?? []) as Descriptor[]).map(d => ({ ...d, id: fromB64url(d.id) })),
    extensions: o['extensions'],
  };

  const credential = (await navigator.credentials.get({ publicKey, signal })) as PublicKeyCredential | null;
  if (!credential) throw new Error(tk('No credential was selected.'));
  const response = credential.response as AuthenticatorAssertionResponse;
  return {
    id: credential.id,
    rawId: toB64url(credential.rawId),
    type: credential.type,
    response: {
      authenticatorData: toB64url(response.authenticatorData),
      clientDataJSON: toB64url(response.clientDataJSON),
      signature: toB64url(response.signature),
      userHandle: toB64url(response.userHandle),
    },
    clientExtensionResults: credential.getClientExtensionResults(),
  };
}
