import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Api } from '../../../core/api';
import { API } from '../../../core/api-endpoints';
import { AuthStore } from '../../../core/auth.store';
import { NxDatePipe, TranslatePipe, t, tk } from '../../../core/i18n';
import { problemMessage } from '../../../core/problem-message';
import { AlertBox } from '../../../shared/ui';
import { InitialAccessToken } from '../models/client-registration.initial-access-token';
import { RegisteredClient } from '../models/client-registration.registered-client';
import { RegistrationPolicy } from '../models/client-registration.registration-policy';

/**
 * Clients that register themselves — MCP clients and AI agents: OAuth 2.0 Dynamic Client Registration (RFC 7591/7592)
 * and client ID metadata documents. The organisation chooses whether registration is off, needs an initial access
 * token, or is open; self-registered clients are public clients with PKCE, always see the consent screen, reach only
 * the API resources opened to them and are deleted after a period without use.
 */
@Component({
  selector: 'nx-client-registration-page',
  imports: [FormsModule, AlertBox, TranslatePipe, NxDatePipe],
  templateUrl: './client-registration-page.html',
})
export class ClientRegistrationPage implements OnInit {
  private readonly api = inject(Api);
  protected readonly store = inject(AuthStore);
  protected readonly policy = signal<RegistrationPolicy | null>(null);
  protected readonly tokens = signal<InitialAccessToken[]>([]);
  protected readonly clients = signal<RegisteredClient[]>([]);
  protected readonly message = signal<string | null>(null);
  protected readonly ok = signal(true);
  /** The value of a token just created: shown once. */
  protected readonly created = signal<string | null>(null);
  protected draft = { mode: 'token', clientMetadataDocuments: false, trustedClientDomains: '', unusedClientDays: 30 };
  protected tokenDraft = { name: '', expiresInDays: 30 as number | null, maxUses: null as number | null };

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  private async refresh(): Promise<void> {
    try {
      const [policy, tokens, clients] = await Promise.all([
        this.api.get<RegistrationPolicy>(API.admin.clientRegistration),
        this.api.get<InitialAccessToken[]>(API.admin.registrationTokens),
        this.api.get<RegisteredClient[]>(API.admin.registeredClients),
      ]);
      this.policy.set(policy);
      this.tokens.set(tokens);
      this.clients.set(clients);
      this.draft = {
        mode: policy.mode,
        clientMetadataDocuments: policy.clientMetadataDocuments,
        trustedClientDomains: policy.trustedClientDomains.join(' '),
        unusedClientDays: policy.unusedClientDays,
      };
    } catch (err) {
      this.ok.set(false);
      this.message.set(problemMessage(err));
    }
  }

  protected savePolicy(): Promise<void> {
    const body = {
      mode: this.draft.mode,
      clientMetadataDocuments: this.draft.clientMetadataDocuments,
      trustedClientDomains: this.draft.trustedClientDomains.split(/[\s,]+/).filter(Boolean),
      unusedClientDays: Number(this.draft.unusedClientDays),
    };
    return this.run(() => this.api.put(API.admin.clientRegistration, body), tk('Saved.'));
  }

  protected createToken(): Promise<void> {
    const body = {
      name: this.tokenDraft.name.trim(),
      expiresInDays: this.tokenDraft.expiresInDays ? Number(this.tokenDraft.expiresInDays) : null,
      maxUses: this.tokenDraft.maxUses ? Number(this.tokenDraft.maxUses) : null,
    };
    return this.run(async () => {
      const result = await this.api.post<{ value: string }>(API.admin.registrationTokens, body);
      this.created.set(result.value);
      this.tokenDraft = { name: '', expiresInDays: 30, maxUses: null };
    }, tk('Token created. Copy it now: it is not shown again.'));
  }

  protected revokeToken(token: InitialAccessToken): Promise<void> {
    if (!confirm(t('Revoke {name}? Clients already registered with it keep working.', { name: token.name })))
      return Promise.resolve();
    return this.run(() => this.api.delete(API.admin.registrationToken(token.id)), tk('Revoked.'));
  }

  protected deleteClient(client: RegisteredClient): Promise<void> {
    if (
      !confirm(
        t('Delete {name}? Its tokens stop working and it must register again.', {
          name: client.name ?? client.clientId,
        }),
      )
    )
      return Promise.resolve();
    return this.run(() => this.api.delete(API.admin.registeredClient(client.applicationId)), tk('Deleted.'));
  }

  protected async copy(value: string): Promise<void> {
    try {
      await navigator.clipboard.writeText(value);
    } catch {
      /* the value stays selectable on the page */
    }
  }

  private async run(action: () => Promise<unknown>, success: string): Promise<void> {
    this.message.set(null);
    try {
      await action();
      this.ok.set(true);
      this.message.set(success);
      await this.refresh();
    } catch (err) {
      this.ok.set(false);
      this.message.set(problemMessage(err));
    }
  }
}
