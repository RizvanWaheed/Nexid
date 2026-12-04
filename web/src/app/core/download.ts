import { readStored } from './read-stored';
import { API } from './api-endpoints';

/** Plain navigations cannot carry headers, so the delegated tenant travels as ?actAs= for admin downloads. */
export function download(url: string): void {
  const actAs = readStored('nexid.actAs');
  if (actAs && url.startsWith(API.prefixes.admin))
    url += (url.includes('?') ? '&' : '?') + 'actAs=' + encodeURIComponent(actAs);
  const a = document.createElement('a');
  a.href = url;
  a.rel = 'noopener';
  document.body.appendChild(a);
  a.click();
  a.remove();
}
