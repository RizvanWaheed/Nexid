import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Api } from '../../../core/api';
import { API } from '../../../core/api-endpoints';
import { AuthStore } from '../../../core/auth.store';
import { captureForm } from '../../../core/capture-form';
import { NxDatePipe, TranslatePipe, t, tk } from '../../../core/i18n';
import { BIOMETRIC_MODALITIES, biometricModality } from '../../../core/models';
import { problemMessage } from '../../../core/problem-message';
import { BiometricCapture } from '../../../shared/biometric-capture/biometric-capture';
import { BiometricCaptured } from '../../../shared/biometric-captured';
import { AlertBox } from '../../../shared/ui';
import { BiometricSubjectPage } from '../models/biometric-subjects.subject-page';
import { BiometricSubject } from '../models/biometric-subjects.subject';
import { BiometricMatchResult } from '../models/biometric-subjects.match-result';
import { ModalityTemplates } from '../models/biometric-subjects.modality-templates';
import { PickedUser } from '../models/picked-user';
import { UserPicker } from '../user-picker/user-picker';

/** What the capture panel is doing: enroll or verify a subject, or search the gallery (1:N). */
type CaptureTask = { kind: 'enroll' | 'verify'; subject: BiometricSubject } | { kind: 'identify' };

/**
 * Biometric subjects of the organisation (bio-subjects) and supervised operations on the modality services:
 * enrollment at a station, a verification test, a gallery search. A subject linked to a user is that user's biometric
 * identity for sign-in.
 */
@Component({
  selector: 'nx-biometric-subjects',
  imports: [FormsModule, AlertBox, BiometricCapture, UserPicker, TranslatePipe, NxDatePipe],
  templateUrl: './biometric-subjects-page.html',
  styleUrl: './biometric-subjects-page.scss',
})
export class BiometricSubjectsPage implements OnInit {
  private readonly api = inject(Api);
  protected readonly store = inject(AuthStore);
  protected readonly modalities = BIOMETRIC_MODALITIES;
  protected readonly label = (slug: string): string => biometricModality(slug).label;
  protected readonly page = signal<BiometricSubjectPage | null>(null);
  protected readonly selected = signal<BiometricSubject | null>(null);
  protected readonly templates = signal<ModalityTemplates[] | null>(null);
  protected readonly task = signal<CaptureTask | null>(null);
  protected readonly result = signal<BiometricMatchResult | null>(null);
  protected readonly busy = signal(false);
  protected readonly message = signal<string | null>(null);
  protected readonly ok = signal(true);
  protected search = '';
  protected modality = 'face';
  protected position = '';
  protected form = { externalId: '', displayName: '', user: null as PickedUser | null };

  async ngOnInit(): Promise<void> {
    await this.load();
  }

  protected async load(skip = 0): Promise<void> {
    await this.run(async () =>
      this.page.set(
        await this.api.get<BiometricSubjectPage>(API.admin.biometricSubjects, { search: this.search, skip, take: 50 }),
      ),
    );
  }

  protected async open(s: BiometricSubject): Promise<void> {
    this.selected.set(s);
    this.templates.set(null);
    this.result.set(null);
    this.task.set(null);
    await this.run(async () =>
      this.templates.set(await this.api.get<ModalityTemplates[]>(API.admin.biometricSubjectTemplates(s.id))),
    );
  }

  protected linkUser(u: PickedUser): void {
    this.form.user = u;
    if (!this.form.externalId) this.form.externalId = `user:${u.id}`;
    if (!this.form.displayName) this.form.displayName = u.displayName ?? u.userName;
  }

  protected async create(): Promise<void> {
    await this.run(async () => {
      const s = await this.api.post<BiometricSubject>(API.admin.biometricSubjects, {
        externalId: this.form.externalId,
        displayName: this.form.displayName || null,
        userId: this.form.user?.id ?? null,
      });
      this.form = { externalId: '', displayName: '', user: null };
      await this.load();
      await this.open(s);
    }, tk('Subject registered.'));
  }

  protected async setStatus(s: BiometricSubject, status: 'Active' | 'Suspended'): Promise<void> {
    await this.run(
      async () => {
        const updated = await this.api.patch<BiometricSubject>(API.admin.biometricSubject(s.id), { status });
        this.selected.set(updated);
        await this.load(this.page()?.skip ?? 0);
      },
      status === 'Active' ? tk('Subject reactivated.') : tk('Subject suspended.'),
    );
  }

  protected async remove(s: BiometricSubject): Promise<void> {
    if (!confirm(t('Delete this subject and every template in every modality?'))) return;
    await this.run(async () => {
      await this.api.delete(API.admin.biometricSubject(s.id));
      this.selected.set(null);
      await this.load();
    }, tk('Subject deleted. Its templates are being erased.'));
  }

  protected async deleteTemplate(modality: string, templateId: string): Promise<void> {
    const s = this.selected();
    if (!s || !confirm(t('Delete this template?'))) return;
    await this.run(async () => {
      await this.api.delete(API.admin.biometricModality(modality, `/subjects/${s.id}/templates/${templateId}`));
      await this.open(s);
    }, tk('Template deleted.'));
  }

  protected async captured(sample: BiometricCaptured): Promise<void> {
    const task = this.task();
    if (!task) return;
    const body = captureForm(
      sample.images,
      { position: this.position || null, maxCandidates: task.kind === 'identify' ? '10' : null },
      sample.source,
    );
    await this.run(async () => {
      if (task.kind === 'enroll') {
        await this.api.post(
          API.admin.biometricModality(this.modality, `/subjects/${task.subject.id}/enrollments`),
          body,
        );
        this.message.set(t('Template enrolled.'));
        await this.open(task.subject);
      } else if (task.kind === 'verify') {
        this.result.set(
          await this.api.post<BiometricMatchResult>(
            API.admin.biometricModality(this.modality, `/subjects/${task.subject.id}/verifications`),
            body,
          ),
        );
      } else {
        this.result.set(
          await this.api.post<BiometricMatchResult>(
            API.admin.biometricModality(this.modality, '/identifications'),
            body,
          ),
        );
      }
    });
    this.task.set(null);
  }

  private async run(action: () => Promise<unknown>, success?: string): Promise<void> {
    this.busy.set(true);
    this.message.set(null);
    try {
      await action();
      this.ok.set(true);
      if (success) this.message.set(success);
    } catch (err) {
      this.ok.set(false);
      this.message.set(problemMessage(err));
    } finally {
      this.busy.set(false);
    }
  }
}
