import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Api } from '../../../core/api';
import { API } from '../../../core/api-endpoints';
import { AuthStore } from '../../../core/auth.store';
import { TranslatePipe, t, tk } from '../../../core/i18n';
import { BIOMETRIC_MODALITIES, biometricModality } from '../../../core/models';
import { problemMessage } from '../../../core/problem-message';
import { AlertBox } from '../../../shared/ui';
import { BiometricCapabilities } from '../models/biometrics.capabilities';
import { BiometricModalityRow } from '../models/biometrics.modality-row';
import { BiometricPolicy } from '../models/biometrics.policy';
import { BiometricStats } from '../models/biometrics.stats';

/**
 * Biometric sign-in policy of the organisation, and the state of each modality service: engine, threshold, liveness,
 * template counts and match rates of the last 30 days, template-key rotation.
 */
@Component({
  selector: 'nx-biometrics',
  imports: [FormsModule, AlertBox, TranslatePipe],
  templateUrl: './biometrics-page.html',
  styleUrl: './biometrics-page.scss',
})
export class BiometricsPage implements OnInit {
  private readonly api = inject(Api);
  protected readonly store = inject(AuthStore);
  protected readonly policy = signal<BiometricPolicy | null>(null);
  protected readonly rows = signal<BiometricModalityRow[]>([]);
  protected readonly message = signal<string | null>(null);
  protected readonly ok = signal(true);
  protected readonly busy = signal(false);
  protected readonly label = (slug: string): string => biometricModality(slug).label;
  protected readonly deployed = computed(
    () => this.policy()?.deployedModalities ?? BIOMETRIC_MODALITIES.map(m => m.slug),
  );

  async ngOnInit(): Promise<void> {
    try {
      this.policy.set(await this.api.get<BiometricPolicy>(API.admin.biometricPolicy));
    } catch (err) {
      this.fail(err);
    }
    await this.loadModalities();
  }

  private async loadModalities(): Promise<void> {
    const since = 30;
    this.rows.set(
      await Promise.all(
        this.deployed().map(async slug => ({
          slug,
          capabilities: await this.api
            .get<BiometricCapabilities>(API.admin.biometricModality(slug, '/capabilities'))
            .catch(() => null),
          stats: await this.api
            .get<BiometricStats>(API.admin.biometricModality(slug, '/stats'), { days: since })
            .catch(() => null),
        })),
      ),
    );
  }

  protected toggle(list: 'modalities' | 'identifyModalities', slug: string, on: boolean): void {
    const p = this.policy();
    if (!p) return;
    const next = on ? [...new Set([...p[list], slug])] : p[list].filter(m => m !== slug);
    this.policy.set({ ...p, [list]: next });
  }

  protected async save(): Promise<void> {
    const p = this.policy();
    if (!p) return;
    await this.run(async () => {
      const body = {
        enabled: p.enabled,
        modalities: p.modalities,
        allowPrimary: p.allowPrimary,
        allowMfa: p.allowMfa,
        allowIdentify: p.allowIdentify,
        identifyModalities: p.identifyModalities,
        identifyMargin: Number(p.identifyMargin),
        requireLiveness: p.requireLiveness,
        allowSelfEnrollment: p.allowSelfEnrollment,
      };
      this.policy.set(await this.api.put<BiometricPolicy>(API.admin.biometricPolicy, body));
    }, tk('Biometric policy saved.'));
  }

  protected async rewrap(slug: string): Promise<void> {
    if (!confirm(t('Re-encrypt every template of this modality with the active key?'))) return;
    await this.run(async () => {
      let remaining = 1;
      let total = 0;
      // Batches of 500 until nothing is left on an old key (or nothing moves).
      for (let i = 0; i < 200 && remaining > 0; i++) {
        const r = await this.api.post<{ rewrapped: number; failed: number; remaining: number }>(
          API.admin.biometricModality(slug, '/keys/rewrap') + '?batchSize=500',
        );
        total += r.rewrapped;
        remaining = r.remaining;
        if (r.rewrapped === 0) break;
      }
      this.message.set(t('{count} templates re-encrypted; {remaining} left.', { count: total, remaining }));
    });
  }

  protected matchRate(s: BiometricStats | null): string {
    return s && s.verifications ? `${Math.round((100 * s.matches) / s.verifications)}%` : '—';
  }

  private async run(action: () => Promise<unknown>, success?: string): Promise<void> {
    this.busy.set(true);
    this.message.set(null);
    try {
      await action();
      this.ok.set(true);
      if (success) this.message.set(success);
    } catch (err) {
      this.fail(err);
    } finally {
      this.busy.set(false);
    }
  }

  private fail(err: unknown): void {
    this.ok.set(false);
    this.message.set(problemMessage(err));
  }
}
