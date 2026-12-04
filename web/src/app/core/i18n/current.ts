import { signal } from '@angular/core';
import { DEFAULT_LOCALE } from './default-locale';

export const current = signal<string>(DEFAULT_LOCALE);
