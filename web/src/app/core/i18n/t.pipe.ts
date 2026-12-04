import { Pipe, PipeTransform } from '@angular/core';
import { t } from './t';

/** `{{ 'Sign in' | t }}`, `{{ 'Not {name}?' | t: { name: tenant.name } }}`. Impure: follows language switches. */
@Pipe({ name: 't', pure: false })
export class TranslatePipe implements PipeTransform {
  transform(text: string | null | undefined, params?: Record<string, unknown> | null): string {
    return t(text, params);
  }
}
