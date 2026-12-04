import { signal } from '@angular/core';
import { LOCALES } from './locales';

export const allowed = signal<readonly string[]>(LOCALES.map(l => l.code));
