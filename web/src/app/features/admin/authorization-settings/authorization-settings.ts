import { Component, computed, inject, input, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Api } from '../../../core/api';
import { problemMessage } from '../../../core/problem-message';
import { TranslatePipe, tk } from '../../../core/i18n';
import { AlertBox } from '../../../shared/ui';
import { AuthorizationProfile } from '../models/settings.authorization-profile';
import { API } from '../../../core/api-endpoints';
import { PlatformModules } from '../../../core/platform-modules.service';

/** Settings → Access control: which access-control models the organisation uses and how entitlements reach applications. */
@Component({
  selector: 'nx-authorization-settings',
  imports: [FormsModule, AlertBox, TranslatePipe],
  templateUrl: './authorization-settings.html',
  styleUrl: './authorization-settings.scss',
})
export class AuthorizationSettings implements OnInit {
  private readonly api = inject(Api);
  private readonly modules = inject(PlatformModules);
  readonly canEdit = input(false);

  protected readonly message = signal<string | null>(null);
  protected readonly ok = signal(true);
  /** A signal, so the zoneless view updates once the profile has loaded. */
  protected readonly profile = signal<AuthorizationProfile | null>(null);
  protected attributes = '';

  private readonly allModels = [
    {
      key: 'rbac',
      label: tk('Role-based (RBAC)'),
      hint: tk('Roles with inheritance, scoped and time-bound assignments, separation of duty'),
    },
    { key: 'groups', label: tk('Group-based'), hint: tk('Static and rule-based groups, nesting, allow/deny grants') },
    {
      key: 'abac',
      label: tk('Attribute-based (ABAC)'),
      hint: tk('Policies over user, resource and context attributes'),
    },
    {
      key: 'rebac',
      label: tk('Relationship-based (ReBAC)'),
      hint: tk('Owners, editors, viewers, folders and teams (Zanzibar)'),
    },
  ];
  /**
   * Models whose service runs here (authz-<model> in Nexid:Modules). A model that is enabled but not deployed is still
   * listed, marked, so it can be switched off; the server refuses to enable one that is not deployed.
   */
  protected readonly models = computed(() =>
    this.allModels
      .filter(m => this.modules.has(`authz-${m.key}`) || this.profile()?.enabledModels.includes(m.key))
      .map(m => ({ ...m, deployed: this.modules.has(`authz-${m.key}`) })),
  );
  /** Without the Groups service, the other models evaluate direct assignments only (no group expansion). */
  protected readonly groupsMissing = computed(() => !this.modules.has('authz-groups'));
  protected readonly deliveries = [
    {
      key: 'token',
      label: tk('In the token (claims)'),
      hint: tk(
        'authz_roles, authz_groups, authz_permissions, authz_attributes in the access token; no call needed, refreshed with the token',
      ),
    },
    {
      key: 'cache',
      label: tk('In Redis (cache)'),
      hint: tk('Written at sign-in; the token carries only authz_ctx; applications read Redis or the entitlements API'),
    },
    {
      key: 'api',
      label: tk('Separate API after authentication'),
      hint: tk('Nothing in the token; applications call /access/v1/evaluation or /v1/decision/entitlements'),
    },
  ];
  protected readonly contents = [
    { key: 'roles', label: tk('Roles') },
    { key: 'groups', label: tk('Groups') },
    { key: 'permissions', label: tk('Permissions') },
    { key: 'attributes', label: tk('Attributes') },
  ];

  async ngOnInit(): Promise<void> {
    try {
      const p = await this.api.get<AuthorizationProfile>(API.admin.tenantSection('authorization'));
      this.attributes = p.attributes.join(', ');
      this.profile.set({
        ...p,
        enabledModels: [...p.enabledModels],
        content: [...p.content],
        attributes: [...p.attributes],
      });
    } catch (err) {
      this.ok.set(false);
      this.message.set(problemMessage(err));
    }
  }

  protected toggle(list: string[], key: string, on: boolean): void {
    const i = list.indexOf(key);
    if (on && i < 0) list.push(key);
    if (!on && i >= 0) list.splice(i, 1);
  }

  protected async save(): Promise<void> {
    const f = this.profile();
    if (!f) return;
    try {
      await this.api.put(API.admin.tenantSection('authorization'), {
        enabledModels: f.enabledModels,
        delivery: f.delivery,
        content: f.content,
        attributes: this.attributes
          .split(',')
          .map(a => a.trim())
          .filter(Boolean),
        includeInIdToken: f.includeInIdToken,
        allTokens: f.allTokens,
        maxTokenBytes: f.maxTokenBytes,
        cacheSeconds: f.cacheSeconds,
        version: f.version,
      });
      this.ok.set(true);
      this.message.set(tk('Saved.'));
      await this.ngOnInit();
    } catch (err) {
      this.ok.set(false);
      this.message.set(problemMessage(err));
    }
  }
}
