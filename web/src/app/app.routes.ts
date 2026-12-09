import { Routes } from '@angular/router';
import { adminGuard } from './core/admin.guard';
import { authGuard } from './core/auth.guard';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'account' },

  // Hosted login (branded per tenant)
  { path: 'login', loadComponent: () => import('./features/auth/login-page/login-page').then(m => m.LoginPage) },
  {
    path: 'login/complete',
    loadComponent: () => import('./features/auth/complete-page/complete-page').then(m => m.LoginCompletePage),
  },
  { path: 'login/mfa', loadComponent: () => import('./features/auth/mfa-page/mfa-page').then(m => m.MfaPage) },
  { path: 'login/link', loadComponent: () => import('./features/auth/link-page/link-page').then(m => m.LinkPage) },
  {
    path: 'consent',
    loadComponent: () => import('./features/auth/consent-page/consent-page').then(m => m.ConsentPage),
  },
  {
    path: 'privacy-consent',
    loadComponent: () =>
      import('./features/auth/privacy-consent-page/privacy-consent-page').then(m => m.PrivacyConsentPage),
  },
  {
    path: 'register',
    loadComponent: () => import('./features/auth/register-page/register-page').then(m => m.RegisterPage),
  },
  {
    path: 'forgot-password',
    loadComponent: () =>
      import('./features/auth/forgot-password-page/forgot-password-page').then(m => m.ForgotPasswordPage),
  },
  {
    path: 'reset-password',
    loadComponent: () =>
      import('./features/auth/reset-password-page/reset-password-page').then(m => m.ResetPasswordPage),
  },
  { path: 'device', loadComponent: () => import('./features/device/device-page/device-page').then(m => m.DevicePage) },
  {
    path: 'confirm-email',
    loadComponent: () => import('./features/auth/confirm-email-page/confirm-email-page').then(m => m.ConfirmEmailPage),
  },

  // Onboarding & reference OIDC client
  {
    path: 'signup',
    loadComponent: () => import('./features/onboarding/signup-page/signup-page').then(m => m.SignupPage),
  },
  {
    path: 'reference',
    loadComponent: () => import('./features/reference/reference-page/reference-page').then(m => m.ReferencePage),
  },
  {
    path: 'reference/callback',
    loadComponent: () => import('./features/reference/reference-page/reference-page').then(m => m.ReferencePage),
  },

  // Self-service account
  {
    path: 'account',
    canActivate: [authGuard],
    loadComponent: () => import('./features/account/account-shell/account-shell').then(m => m.AccountShell),
    children: [
      {
        path: '',
        loadComponent: () => import('./features/account/profile-page/profile-page').then(m => m.ProfilePage),
      },
      {
        path: 'security',
        loadComponent: () => import('./features/account/security-page/security-page').then(m => m.SecurityPage),
      },
      {
        path: 'sessions',
        loadComponent: () => import('./features/account/sessions-page/sessions-page').then(m => m.MySessionsPage),
      },
      {
        path: 'access',
        loadComponent: () => import('./features/account/access-page/access-page').then(m => m.AccessPage),
      },
      {
        path: 'privacy',
        loadComponent: () => import('./features/account/privacy-page/privacy-page').then(m => m.PrivacyPage),
      },
      {
        path: 'agent-approvals',
        loadComponent: () =>
          import('./features/account/agent-approvals-page/agent-approvals-page').then(m => m.AgentApprovalsPage),
      },
    ],
  },

  // Admin portal
  {
    path: 'admin',
    canActivate: [adminGuard],
    loadComponent: () => import('./features/admin/admin-shell/admin-shell').then(m => m.AdminShell),
    children: [
      {
        path: '',
        loadComponent: () => import('./features/admin/dashboard-page/dashboard-page').then(m => m.DashboardPage),
      },
      { path: 'users', loadComponent: () => import('./features/admin/users-page/users-page').then(m => m.UsersPage) },
      {
        path: 'users/:id',
        loadComponent: () => import('./features/admin/user-detail-page/user-detail-page').then(m => m.UserDetailPage),
      },
      {
        path: 'groups',
        loadComponent: () => import('./features/admin/groups-page/groups-page').then(m => m.GroupsPage),
      },
      {
        path: 'groups/:id',
        loadComponent: () =>
          import('./features/admin/group-detail-page/group-detail-page').then(m => m.GroupDetailPage),
      },
      { path: 'apps', loadComponent: () => import('./features/admin/apps-page/apps-page').then(m => m.AppsPage) },
      {
        path: 'apps/:id',
        loadComponent: () => import('./features/admin/app-detail-page/app-detail-page').then(m => m.AppDetailPage),
      },
      {
        path: 'identity-providers',
        loadComponent: () => import('./features/admin/providers-page/providers-page').then(m => m.ProvidersPage),
      },
      { path: 'ldap', loadComponent: () => import('./features/admin/ldap-page/ldap-page').then(m => m.LdapPage) },
      {
        path: 'saml',
        loadComponent: () => import('./features/admin/saml-idps-page/saml-idps-page').then(m => m.SamlIdpsPage),
      },
      {
        path: 'kerberos',
        loadComponent: () => import('./features/admin/kerberos-page/kerberos-page').then(m => m.KerberosPage),
      },
      { path: 'scim', loadComponent: () => import('./features/admin/scim-page/scim-page').then(m => m.ScimPage) },
      {
        path: 'biometrics',
        loadComponent: () => import('./features/admin/biometrics-page/biometrics-page').then(m => m.BiometricsPage),
      },
      {
        path: 'biometric-subjects',
        loadComponent: () =>
          import('./features/admin/biometric-subjects-page/biometric-subjects-page').then(m => m.BiometricSubjectsPage),
      },
      {
        path: 'sessions',
        loadComponent: () => import('./features/admin/sessions-page/sessions-page').then(m => m.AdminSessionsPage),
      },
      {
        path: 'access-requests',
        loadComponent: () =>
          import('./features/admin/access-requests-page/access-requests-page').then(m => m.AccessRequestsPage),
      },
      {
        path: 'reviews',
        loadComponent: () => import('./features/admin/reviews-page/reviews-page').then(m => m.ReviewsPage),
      },
      {
        path: 'reports',
        loadComponent: () => import('./features/admin/reports-page/reports-page').then(m => m.ReportsPage),
      },
      { path: 'audit', loadComponent: () => import('./features/admin/audit-page/audit-page').then(m => m.AuditPage) },
      {
        path: 'siem',
        loadComponent: () => import('./features/admin/webhooks-page/webhooks-page').then(m => m.WebhooksPage),
      },
      {
        path: 'privacy',
        loadComponent: () => import('./features/admin/privacy-page/privacy-page').then(m => m.DsarPage),
      },
      {
        path: 'api-resources',
        loadComponent: () =>
          import('./features/admin/api-resources-page/api-resources-page').then(m => m.ApiResourcesPage),
      },
      {
        path: 'client-registration',
        loadComponent: () =>
          import('./features/admin/client-registration-page/client-registration-page').then(
            m => m.ClientRegistrationPage,
          ),
      },
      {
        path: 'agent-approvals',
        loadComponent: () =>
          import('./features/admin/agent-approvals-page/agent-approvals-page').then(m => m.AgentApprovalsAdminPage),
      },
      {
        path: 'settings',
        loadComponent: () => import('./features/admin/settings-page/settings-page').then(m => m.SettingsPage),
      },
    ],
  },

  { path: '**', redirectTo: 'account' },
];
