import { Component, inject, input, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { Api } from '../../../core/api';
import { problemMessage } from '../../../core/problem-message';
import { readStored } from '../../../core/read-stored';
import { TenantService } from '../../../core/tenant.service';
import { writeStored } from '../../../core/write-stored';
import { AlertBox } from '../../../shared/ui';
import { ReferenceConfig } from '../models/reference.reference-config';
import { TokenResponse } from '../models/reference.token-response';
import { TranslatePipe } from '../../../core/i18n';
import { API } from '../../../core/api-endpoints';
import { publicEndpoints } from '../../../core/public-endpoints';

/**
 * Reference App: a standalone OIDC relying party (public client, authorization code + PKCE) that integrates with
 * the platform exactly like any third-party SPA would — through /connect/* endpoints only.
 */
@Component({
  selector: 'nx-reference',
  imports: [FormsModule, AlertBox, TranslatePipe],
  templateUrl: './reference-page.html',
  styleUrl: './reference-page.scss',
})
export class ReferencePage implements OnInit {
  protected readonly endpoints = publicEndpoints();
  private readonly api = inject(Api);
  private readonly router = inject(Router);
  private readonly tenants = inject(TenantService);
  readonly tenant = input<string>();
  readonly code = input<string>();
  readonly state = input<string>();
  readonly errorParam = input<string | undefined>(undefined, { alias: 'error' });
  readonly errorDescription = input<string | undefined>(undefined, { alias: 'error_description' });

  protected readonly config = signal<ReferenceConfig | null>(null);
  protected readonly tokens = signal<TokenResponse | null>(null);
  protected readonly idClaims = signal('');
  protected readonly accessClaims = signal('');
  protected readonly userInfo = signal('');
  protected readonly tokenSummary = signal('');
  protected readonly error = signal<string | null>(null);
  protected tenantInput = '';

  async ngOnInit(): Promise<void> {
    if (this.errorParam()) this.error.set(`${this.errorParam()}: ${this.errorDescription() ?? ''}`);
    const slug = this.tenant() ?? readSession('ref.tenant') ?? this.tenants.slug();
    if (slug) await this.loadConfig(slug);
    if (this.code()) await this.handleCallback();
    else {
      const stored = readSession('ref.tokens');
      if (stored) await this.show(JSON.parse(stored) as TokenResponse);
    }
  }

  protected async loadConfig(slug: string): Promise<void> {
    try {
      this.tenants.set(slug);
      this.config.set(await this.api.get<ReferenceConfig>(API.onboarding.referenceClient, { tenant: slug }));
      writeSession('ref.tenant', slug);
    } catch (err) {
      this.error.set(problemMessage(err));
    }
  }

  protected async login(acr?: string, prompt?: string): Promise<void> {
    const cfg = this.config()!;
    const verifier = randomString(64);
    const state = randomString(24);
    const nonce = randomString(24);
    writeSession('ref.pkce', JSON.stringify({ verifier, state, nonce }));
    const challenge = base64url(
      new Uint8Array(await crypto.subtle.digest('SHA-256', new TextEncoder().encode(verifier))),
    );
    const params = new URLSearchParams({
      response_type: 'code',
      client_id: cfg.clientId,
      redirect_uri: cfg.redirectUri,
      scope: cfg.scopes,
      state,
      nonce,
      code_challenge: challenge,
      code_challenge_method: 'S256',
    });
    if (acr) params.set('acr_values', acr);
    if (prompt) params.set('prompt', prompt);
    location.assign(`${API.protocol.authorize}?${params}`);
  }

  private async handleCallback(): Promise<void> {
    const cfg = this.config();
    const pkce = JSON.parse(readSession('ref.pkce') ?? 'null') as {
      verifier: string;
      state: string;
      nonce: string;
    } | null;
    if (!cfg || !pkce || pkce.state !== this.state()) {
      this.error.set('State mismatch — possible CSRF or expired sign-in.');
      return;
    }
    const tokens = await this.tokenRequest({
      grant_type: 'authorization_code',
      code: this.code()!,
      redirect_uri: cfg.redirectUri,
      code_verifier: pkce.verifier,
      client_id: cfg.clientId,
    });
    if (!tokens) return;
    const id = decodeJwt(tokens.id_token);
    if (id?.['nonce'] !== pkce.nonce) {
      this.error.set('Nonce mismatch in ID token.');
      return;
    }
    sessionStorage.removeItem('ref.pkce');
    await this.show(tokens);
    await this.router.navigate(['/reference'], { replaceUrl: true });
  }

  protected async refresh(): Promise<void> {
    const t = this.tokens();
    if (!t?.refresh_token) {
      this.error.set('No refresh token (request the offline_access scope).');
      return;
    }
    const tokens = await this.tokenRequest({
      grant_type: 'refresh_token',
      refresh_token: t.refresh_token,
      client_id: this.config()!.clientId,
    });
    if (tokens) await this.show({ ...tokens, id_token: tokens.id_token ?? t.id_token });
  }

  protected logout(): void {
    const t = this.tokens();
    sessionStorage.removeItem('ref.tokens');
    const params = new URLSearchParams({
      post_logout_redirect_uri: this.config()!.postLogoutRedirectUri,
      client_id: this.config()!.clientId,
    });
    if (t?.id_token) params.set('id_token_hint', t.id_token);
    location.assign(`${API.protocol.endSession}?${params}`);
  }

  private async tokenRequest(body: Record<string, string>): Promise<TokenResponse | null> {
    const res = await fetch(API.protocol.token, {
      method: 'POST',
      headers: { 'Content-Type': 'application/x-www-form-urlencoded' },
      body: new URLSearchParams(body),
    });
    const json = await res.json();
    if (!res.ok) {
      this.error.set(`${json.error}: ${json.error_description ?? ''}`);
      this.tokens.set(null);
      sessionStorage.removeItem('ref.tokens');
      return null;
    }
    this.error.set(null);
    return json as TokenResponse;
  }

  private async show(tokens: TokenResponse): Promise<void> {
    writeSession('ref.tokens', JSON.stringify(tokens));
    this.tokens.set(tokens);
    this.idClaims.set(JSON.stringify(decodeJwt(tokens.id_token), null, 2));
    this.accessClaims.set(JSON.stringify(decodeJwt(tokens.access_token), null, 2));
    this.tokenSummary.set(
      JSON.stringify(
        {
          token_type: tokens.token_type,
          expires_in: tokens.expires_in,
          scope: tokens.scope,
          refresh_token: tokens.refresh_token ? '(present)' : '(none)',
        },
        null,
        2,
      ),
    );
    const res = await fetch(API.protocol.userinfo, { headers: { Authorization: `Bearer ${tokens.access_token}` } });
    this.userInfo.set(
      res.ok
        ? JSON.stringify(await res.json(), null, 2)
        : `HTTP ${res.status} — ${res.headers.get('WWW-Authenticate') ?? ''}`,
    );
  }
}

function randomString(bytes: number): string {
  return base64url(crypto.getRandomValues(new Uint8Array(bytes)));
}

function base64url(bytes: Uint8Array): string {
  let s = '';
  for (const b of bytes) s += String.fromCharCode(b);
  return btoa(s).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/, '');
}

function decodeJwt(token: string | undefined): Record<string, unknown> | null {
  if (!token) return null;
  const part = token.split('.')[1];
  if (!part) return null;
  try {
    const json = decodeURIComponent(
      Array.from(
        atob(part.replace(/-/g, '+').replace(/_/g, '/')),
        c => '%' + c.charCodeAt(0).toString(16).padStart(2, '0'),
      ).join(''),
    );
    return JSON.parse(json) as Record<string, unknown>;
  } catch {
    return null;
  }
}

function readSession(key: string): string | null {
  try {
    return sessionStorage.getItem(key);
  } catch {
    return readStored(key);
  }
}

function writeSession(key: string, value: string): void {
  try {
    sessionStorage.setItem(key, value);
  } catch {
    writeStored(key, value);
  }
}
