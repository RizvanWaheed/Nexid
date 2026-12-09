import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Api } from '../../../core/api';
import { problemMessage } from '../../../core/problem-message';
import { TenantService } from '../../../core/tenant.service';
import { AlertBox } from '../../../shared/ui';
import { AuthLayout } from '../../auth/auth-layout/auth-layout';
import { SignupResult } from '../models/signup.signup-result';
import { Region } from '../models/signup.region';
import { TranslatePipe } from '../../../core/i18n';
import { API } from '../../../core/api-endpoints';

/** Step 1 of onboarding: create an environment on the Free plan (no credit card). */
@Component({
  selector: 'nx-signup',
  imports: [FormsModule, RouterLink, AuthLayout, AlertBox, TranslatePipe],
  templateUrl: './signup-page.html',
  styleUrl: './signup-page.scss',
})
export class SignupPage implements OnInit {
  private readonly api = inject(Api);
  private readonly tenants = inject(TenantService);
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly slugError = signal<string | null>(null);
  protected readonly result = signal<SignupResult | null>(null);
  /** Data regions of the installation (empty: single region, no choice shown). */
  protected readonly regions = signal<Region[]>([]);
  protected region = '';
  protected org = '';
  protected slug = '';
  protected name = '';
  protected email = '';
  protected password = '';
  protected accept = false;
  private slugEdited = false;
  private timer?: ReturnType<typeof setTimeout>;

  async ngOnInit(): Promise<void> {
    try {
      const list = await this.api.get<Region[]>(API.onboarding.regions);
      this.regions.set(list.length > 1 ? list : []);
      this.region = list.find(r => r.current)?.code ?? '';
    } catch {
      this.regions.set([]);
    }
  }

  /** Another region is a separate installation: sign up there so the data never leaves it. */
  protected changeRegion(code: string): void {
    const target = this.regions().find(r => r.code === code);
    if (target && !target.current && target.publicOrigin) {
      location.assign(new URL('/signup', target.publicOrigin).toString());
    }
  }

  protected suggestSlug(org: string): void {
    if (this.slugEdited && this.slug) return;
    this.slug = org
      .toLowerCase()
      .normalize('NFD')
      .replace(/[̀-ͯ]/g, '')
      .replace(/[^a-z0-9]+/g, '-')
      .replace(/^-+|-+$/g, '')
      .slice(0, 40);
    this.checkSlug(false);
  }

  protected checkSlug(manual = true): void {
    if (manual) this.slugEdited = true;
    clearTimeout(this.timer);
    if (!this.slug) {
      this.slugError.set(null);
      return;
    }
    this.timer = setTimeout(async () => {
      try {
        const r = await this.api.get<{ available: boolean; error: string | null }>(API.onboarding.slugAvailable, {
          slug: this.slug,
        });
        this.slugError.set(r.available ? null : r.error);
      } catch {
        /* ignore transient errors */
      }
    }, 350);
  }

  protected async submit(): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    try {
      const r = await this.api.post<SignupResult>(API.onboarding.signup, {
        organisationName: this.org,
        slug: this.slug,
        email: this.email,
        password: this.password,
        displayName: this.name || null,
        acceptTerms: this.accept,
      });
      this.tenants.set(r.tenant.slug);
      this.result.set(r);
    } catch (err) {
      this.error.set(problemMessage(err));
    } finally {
      this.busy.set(false);
    }
  }
}
