import { Component, inject, input, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { Api } from '../../../core/api';
import { problemMessage } from '../../../core/problem-message';
import { AuthStore } from '../../../core/auth.store';
import {
  ALL_LOGIN_METHODS,
  ClaimMapping,
  LOGIN_METHOD_FLAGS,
  MfaPolicyMode,
  PROTOCOL_LABELS,
} from '../../../core/models';
import { AlertBox, WordsPipe } from '../../../shared/ui';
import { UserPicker } from '../user-picker/user-picker';
import { OidcSettings } from '../protocols/oidc-settings/oidc-settings';
import { SamlSettings } from '../protocols/saml-settings/saml-settings';
import { WsFedSettings } from '../protocols/wsfed-settings/wsfed-settings';
import { LdapAppSettings } from '../protocols/ldap-app-settings/ldap-app-settings';
import { RadiusSettings } from '../protocols/radius-settings/radius-settings';
import { AppDetail } from '../models/app-detail.app-detail';
import { Assignment } from '../models/app-detail.assignment';
import { GroupOption } from '../models/app-detail.group-option';
import { Tab } from '../models/app-detail.tab';
import { NxDatePipe, TranslatePipe, t, tk } from '../../../core/i18n';
import { API } from '../../../core/api-endpoints';
import { environment } from '../../../../environments/environment';

const ATTRIBUTES = [
  'email',
  'username',
  'displayname',
  'givenname',
  'familyname',
  'department',
  'jobtitle',
  'locale',
  'phonenumber',
  'externalid',
  'userid',
  'source',
  'tenantslug',
  'tenantname',
];

/** Converts the enum flags the API returns ("Password, Passkey" or a number) into a bitmask. */
function toFlags(value: string | number): number {
  if (typeof value === 'number') return value;
  if (value === 'All') return ALL_LOGIN_METHODS;
  return value
    .split(',')
    .map(v => v.trim())
    .reduce((acc, v) => acc | (LOGIN_METHOD_FLAGS[v as keyof typeof LOGIN_METHOD_FLAGS] ?? 0), 0);
}

@Component({
  selector: 'nx-app-detail',
  imports: [
    FormsModule,
    RouterLink,
    AlertBox,
    WordsPipe,
    UserPicker,
    OidcSettings,
    SamlSettings,
    WsFedSettings,
    LdapAppSettings,
    RadiusSettings,
    TranslatePipe,
    NxDatePipe,
  ],
  templateUrl: './app-detail-page.html',
  styleUrl: './app-detail-page.scss',
})
export class AppDetailPage implements OnInit {
  protected readonly examples = environment.examples;
  private readonly api = inject(Api);
  private readonly router = inject(Router);
  protected readonly store = inject(AuthStore);
  readonly id = input.required<string>();

  protected readonly tabs: Tab[] = [tk('Sign-in policy'), tk('Protocol'), tk('Claims'), tk('Roles')];
  protected readonly tab = signal<Tab>('Sign-in policy');
  protected readonly methods = [
    { flag: LOGIN_METHOD_FLAGS.Password, label: tk('Password') },
    { flag: LOGIN_METHOD_FLAGS.Passkey, label: tk('Passkey') },
    { flag: LOGIN_METHOD_FLAGS.Social, label: tk('Social login') },
    { flag: LOGIN_METHOD_FLAGS.Ldap, label: 'LDAP / AD' },
    { flag: LOGIN_METHOD_FLAGS.Federation, label: tk('Enterprise federation (OIDC/SAML)') },
    { flag: LOGIN_METHOD_FLAGS.Kerberos, label: 'Windows (Kerberos)' },
    { flag: LOGIN_METHOD_FLAGS.Biometric, label: tk('Biometric (face, fingerprint, …)') },
    { flag: LOGIN_METHOD_FLAGS.EmailLink, label: tk('E-mail link or code (passwordless)') },
  ];
  protected readonly protocolLabels = PROTOCOL_LABELS;
  protected readonly attributes = ATTRIBUTES;
  protected readonly origin = location.origin;

  protected readonly app = signal<AppDetail | null>(null);
  protected readonly groups = signal<GroupOption[]>([]);
  protected readonly assignments = signal<Assignment[]>([]);
  protected readonly message = signal<string | null>(null);
  protected readonly ok = signal(true);

  protected policy = {
    mfaPolicy: 'Optional' as MfaPolicyMode,
    mfaGroupIds: [] as string[],
    requireAssignment: false,
    ownerUserId: null as string | null,
    enabled: true,
    logoUrl: '',
    requireConsent: false,
    privacyPolicyUrl: '',
    termsUrl: '',
  };
  protected methodsMask = ALL_LOGIN_METHODS;
  protected details = { displayName: '', description: '' };
  protected claims: ClaimMapping[] = [];
  protected role = {
    name: '',
    description: '',
    requestable: false,
    maxDurationDays: null as number | null,
    privileged: false,
  };
  protected groupAssign = { roleId: null as string | null, groupId: null as string | null };

  async ngOnInit(): Promise<void> {
    await this.refresh();
    this.groups.set(await this.api.get<GroupOption[]>(API.admin.groups));
  }

  protected async refresh(): Promise<void> {
    // Application and policy from the App Registry; roles and assignments from the Directory service.
    const [detail, roles, assignments] = await Promise.all([
      this.api.get<Omit<AppDetail, 'roles'>>(API.admin.app(this.id())),
      this.api.get<AppDetail['roles']>(API.admin.appRoles(this.id())),
      this.api.get<Assignment[]>(API.admin.appAssignments(this.id())),
    ]);
    const a: AppDetail = { ...detail, roles };
    this.app.set(a);
    this.assignments.set(assignments);
    this.policy = {
      mfaPolicy: a.mfaPolicy,
      mfaGroupIds: [...a.mfaGroupIds],
      requireAssignment: a.requireAssignment,
      ownerUserId: a.ownerUserId,
      enabled: a.enabled,
      logoUrl: a.logoUrl ?? '',
      requireConsent: a.requireConsent ?? false,
      privacyPolicyUrl: a.privacyPolicyUrl ?? '',
      termsUrl: a.termsUrl ?? '',
    };
    this.methodsMask = toFlags(a.allowedLoginMethods);
    this.details = { displayName: a.displayName, description: a.description ?? '' };
    this.claims = a.claimMappings.map(c => ({ ...c }));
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

  protected toggleGroup(id: string): void {
    const ids = this.policy.mfaGroupIds;
    this.policy.mfaGroupIds = ids.includes(id) ? ids.filter(x => x !== id) : [...ids, id];
  }

  protected hasMethod(flag: number): boolean {
    return (this.methodsMask & flag) !== 0;
  }

  protected toggleMethod(flag: number): void {
    this.methodsMask ^= flag;
  }

  protected savePolicy(): Promise<void> {
    return this.run(
      () =>
        this.api.put(API.admin.appPolicy(this.id()), {
          ...this.policy,
          logoUrl: this.policy.logoUrl || null,
          privacyPolicyUrl: this.policy.privacyPolicyUrl || null,
          termsUrl: this.policy.termsUrl || null,
          allowedLoginMethods: this.methodsMask,
        }),
      tk('Sign-in policy saved.'),
    );
  }

  protected saveDetails(): Promise<void> {
    return this.run(
      () =>
        this.api.put(API.admin.app(this.id()), {
          displayName: this.details.displayName,
          description: this.details.description || null,
        }),
      tk('Application saved.'),
    );
  }

  protected addClaim(): void {
    this.claims.push({
      claimType: '',
      source: 'UserAttribute',
      value: 'department',
      requiredScope: null,
      includeInIdToken: true,
      includeInAccessToken: true,
    });
  }

  protected saveClaims(): Promise<void> {
    const payload = this.claims.map(c => ({
      ...c,
      requiredScope: c.requiredScope || null,
      value: c.source === 'UserAttribute' || c.source === 'Static' ? c.value : null,
    }));
    return this.run(() => this.api.put(API.admin.appClaims(this.id()), payload), tk('Claim mappings saved.'));
  }

  protected addRole(): Promise<void> {
    return this.run(async () => {
      await this.api.post(API.admin.appRoles(this.id()), {
        ...this.role,
        maxDurationDays: this.role.maxDurationDays || null,
      });
      this.role = { name: '', description: '', requestable: false, maxDurationDays: null, privileged: false };
    }, tk('Role created.'));
  }

  protected deleteRole(roleId: string): Promise<void> | void {
    if (!confirm(t('Delete this role and all its assignments?'))) return;
    return this.run(() => this.api.delete(API.admin.appRole(this.id(), roleId)), tk('Role deleted.'));
  }

  protected assignGroup(): Promise<void> {
    const groupId = this.groupAssign.groupId;
    if (!groupId) return Promise.resolve();
    return this.run(
      () => this.api.post(API.admin.groupRoles(groupId), { appRoleId: this.groupAssign.roleId }),
      tk('Role assigned to group.'),
    );
  }

  protected async remove(): Promise<void> {
    if (!confirm(t('Delete this application? Its protocol registration, tokens and sessions stop working.'))) return;
    await this.api.delete(API.admin.app(this.id()));
    await this.router.navigate(['/admin/apps']);
  }
}
