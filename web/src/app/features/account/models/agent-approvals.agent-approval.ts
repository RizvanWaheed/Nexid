/** An application (often an AI agent) asking the user's approval to act for them (OpenID Connect CIBA). */
export interface AgentApproval {
  id: string;
  clientName: string;
  logoUrl: string | null;
  /** Text the application also shows: approve only if both match. */
  bindingMessage: string | null;
  scopes: string[];
  resourceName: string | null;
  createdAt: string;
  expiresAt: string;
}
