import { Branding } from './models';
import { HEX } from './hex';

/** Applies tenant branding through CSS custom properties (no tenant-supplied CSS is ever injected). */
export function applyBranding(b: Branding | null | undefined, title?: string): void {
  const root = document.documentElement.style;
  const set = (name: string, value: string | undefined) => {
    if (value && HEX.test(value)) root.setProperty(name, value);
  };
  set('--brand-primary', b?.primaryColor);
  set('--brand-accent', b?.accentColor);
  set('--brand-bg', b?.backgroundColor);
  set('--brand-surface', b?.surfaceColor);
  set('--brand-text', b?.textColor);
  if (title) document.title = title;

  if (b?.faviconUrl?.startsWith('https://')) {
    let link = document.querySelector<HTMLLinkElement>('link[rel="icon"]');
    if (!link) {
      link = document.createElement('link');
      link.rel = 'icon';
      document.head.appendChild(link);
    }
    link.href = b.faviconUrl;
  }
}
