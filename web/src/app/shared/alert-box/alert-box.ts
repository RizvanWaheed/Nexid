import { Component, input } from '@angular/core';
import { TranslatePipe } from '../../core/i18n';

/** Alert; the message is translated when the catalog has it (client messages, known server problem titles). */
@Component({
  selector: 'nx-alert',
  imports: [TranslatePipe],
  templateUrl: './alert-box.html',
  styleUrl: './alert-box.scss',
})
export class AlertBox {
  readonly message = input<string | null | undefined>(null);
  readonly kind = input<'error' | 'success' | 'info' | 'warn'>('error');
}
