/** Resolves a link from the endpoint catalogue against the console's origin (links are relative when the issuer is same-origin). */
export function absoluteUrl(url: string): string {
  return new URL(url, location.origin).href;
}
