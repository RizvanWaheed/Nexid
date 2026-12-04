export interface SignupResult {
  tenant: { id: string; slug: string; name: string; plan: string };
  referenceClientId: string;
  loginUrl: string;
}
