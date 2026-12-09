/** A token that allows registering clients (RFC 7591 §3, initial access token); its value is shown once. */
export interface InitialAccessToken {
  id: string;
  name: string;
  createdAt: string;
  expiresAt: string | null;
  maxUses: number | null;
  uses: number;
  revokedAt: string | null;
  usable: boolean;
}
