import { booleanAttribute, Component, computed, input } from '@angular/core';
import { availableLocales } from '../available-locales';
import { locale } from '../locale';
import { useLocale } from '../use-locale';
import { TranslatePipe } from '../t.pipe';

/** Language selector (native names). Hidden when the tenant offers a single language. */
@Component({
  selector: 'nx-language-picker',
  imports: [TranslatePipe],
  templateUrl: './language-picker.html',
  styleUrl: './language-picker.scss',
})
export class LanguagePicker {
  readonly compact = input(false, { transform: booleanAttribute });
  protected readonly options = availableLocales;
  protected readonly current = computed(() => locale());

  protected choose(code: string): void {
    void useLocale(code);
  }
}
