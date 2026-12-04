import { Injectable, signal } from '@angular/core';
import { readStored } from './read-stored';
import { writeStored } from './write-stored';

/** Tenant chosen for the hosted login (from ?tenant=, the subdomain or the last visit). */
@Injectable({ providedIn: 'root' })
export class TenantService {
  readonly slug = signal<string | null>(readStored('nexid.tenant'));
  /** Descendant tenant an administrator is currently managing (hierarchy delegation). */
  readonly actAs = signal<string | null>(readStored('nexid.actAs'));

  setActAs(tenantId: string | null): void {
    this.actAs.set(tenantId);
    writeStored('nexid.actAs', tenantId);
  }

  set(slug: string | null): void {
    const value = slug?.trim().toLowerCase() || null;
    this.slug.set(value);
    writeStored('nexid.tenant', value);
  }
}
