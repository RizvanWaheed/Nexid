import { API } from './api-endpoints';
/** Server routes (protocol endpoints, /api) need a full navigation; SPA routes use the router. */
export function isServerUrl(url: string): boolean {
  return API.serverPathPrefixes.some(prefix => url.startsWith(prefix));
}
