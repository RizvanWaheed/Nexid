import { Pipe, PipeTransform } from '@angular/core';
import { t } from '../core/i18n';

/** Splits enum-like PascalCase into words, then translates: "RequiredForGroups" → "Required for groups". */
@Pipe({ name: 'words', pure: false })
export class WordsPipe implements PipeTransform {
  transform(value: string | null | undefined): string {
    if (!value) return '';
    const s = value.replace(/([a-z])([A-Z])/g, '$1 $2').toLowerCase();
    return t(s.charAt(0).toUpperCase() + s.slice(1));
  }
}
