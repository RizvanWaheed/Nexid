import { signal } from '@angular/core';

export const catalog = signal<Readonly<Record<string, string>>>({});
