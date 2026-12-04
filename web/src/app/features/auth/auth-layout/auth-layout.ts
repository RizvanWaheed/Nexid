import { Component, input } from '@angular/core';
import { AuthContext } from '../../../core/models';
import { LanguagePicker, TranslatePipe } from '../../../core/i18n';

@Component({
  selector: 'nx-auth-layout',
  imports: [TranslatePipe, LanguagePicker],
  templateUrl: './auth-layout.html',
  styleUrl: './auth-layout.scss',
})
export class AuthLayout {
  readonly ctx = input<AuthContext | null>(null);
  readonly loading = input(false);

  protected initial(): string {
    const name = this.ctx()?.branding?.displayName ?? this.ctx()?.tenant?.name ?? 'N';
    return name.charAt(0).toUpperCase();
  }
}
