import { computed } from '@angular/core';
import { LOCALES } from './locales';
import { allowed } from './allowed';

/** Locales the current tenant offers (all by default). */
export const availableLocales = computed(() => LOCALES.filter(l => allowed().includes(l.code)));
