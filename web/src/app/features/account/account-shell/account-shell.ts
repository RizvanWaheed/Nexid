import { Component, inject } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthStore } from '../../../core/auth.store';
import { PlatformModules } from '../../../core/platform-modules.service';
import { LanguagePicker, TranslatePipe } from '../../../core/i18n';

@Component({
  selector: 'nx-account-shell',
  imports: [RouterOutlet, RouterLink, RouterLinkActive, TranslatePipe, LanguagePicker],
  templateUrl: './account-shell.html',
  styleUrl: './account-shell.scss',
})
export class AccountShell {
  protected readonly store = inject(AuthStore);
  /** Privacy & data needs the privacy module (Nexid:Modules). */
  protected readonly modules = inject(PlatformModules);
}
