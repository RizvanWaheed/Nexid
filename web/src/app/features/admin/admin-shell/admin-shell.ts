import { Component, computed, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { TenantService } from '../../../core/tenant.service';
import { PlatformModules } from '../../../core/platform-modules.service';
import { AuthStore } from '../../../core/auth.store';
import { NavItem } from '../models/admin-shell.nav-item';
import { LanguagePicker, TranslatePipe, tk } from '../../../core/i18n';

@Component({
  selector: 'nx-admin-shell',
  imports: [RouterOutlet, RouterLink, RouterLinkActive, FormsModule, TranslatePipe, LanguagePicker],
  templateUrl: './admin-shell.html',
  styleUrl: './admin-shell.scss',
})
export class AdminShell {
  protected readonly store = inject(AuthStore);
  protected readonly tenants = inject(TenantService);

  private readonly modules = inject(PlatformModules);

  private readonly allNav: { title: string; items: NavItem[] }[] = [
    { title: tk('Overview'), items: [{ path: '/admin', label: tk('Dashboard'), exact: true }] },
    {
      title: tk('Directory'),
      items: [
        { path: '/admin/users', label: tk('Users') },
        { path: '/admin/groups', label: tk('Groups') },
      ],
    },
    {
      title: tk('Access'),
      items: [
        { path: '/admin/apps', label: tk('Applications') },
        { path: '/admin/api-resources', label: tk('API resources'), module: 'oauth' },
        { path: '/admin/client-registration', label: tk('Client registration'), module: 'oauth' },
        { path: '/admin/agent-approvals', label: tk('Agent approvals (CIBA)'), module: 'oauth' },
        { path: '/admin/identity-providers', label: tk('Social & OIDC federation'), module: 'federation' },
        { path: '/admin/saml', label: tk('SAML federation'), module: 'saml' },
        { path: '/admin/ldap', label: tk('LDAP / Active Directory'), module: 'ldap' },
        { path: '/admin/kerberos', label: tk('Windows sign-in (Kerberos)'), module: 'kerberos' },
        { path: '/admin/scim', label: tk('SCIM provisioning'), module: 'scim' },
        { path: '/admin/biometrics', label: tk('Biometric sign-in'), module: 'biometric' },
        { path: '/admin/biometric-subjects', label: tk('Biometric subjects'), module: 'bio-subjects' },
        { path: '/admin/sessions', label: tk('Sessions') },
      ],
    },
    {
      title: tk('Governance'),
      items: [
        { path: '/admin/access-requests', label: tk('Access requests'), module: 'governance' },
        { path: '/admin/reviews', label: tk('Access reviews'), module: 'governance' },
        { path: '/admin/reports', label: tk('Compliance reports'), module: 'governance' },
      ],
    },
    {
      title: tk('Compliance'),
      items: [
        { path: '/admin/audit', label: tk('Audit log') },
        { path: '/admin/siem', label: tk('SIEM webhooks') },
        { path: '/admin/privacy', label: tk('Privacy'), module: 'privacy' },
      ],
    },
    { title: tk('Organisation'), items: [{ path: '/admin/settings', label: tk('Settings & branding') }] },
  ];

  /** The navigation without pages of modules this installation does not run; empty sections are dropped. */
  protected readonly nav = computed(() =>
    this.allNav
      .map(section => ({ ...section, items: section.items.filter(i => !i.module || this.modules.has(i.module)) }))
      .filter(section => section.items.length),
  );

  protected actAs(id: string | null): void {
    this.tenants.setActAs(id);
    location.assign('/admin'); // reload every view against the selected tenant
  }
}
