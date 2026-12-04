/** POST /api/session/establish */
export interface EstablishResult {
  status: 'ok' | 'mfa_required';
  pendingToken?: string | null;
  methods?: string[] | null;
}
