import { HttpClient } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API } from './api-endpoints';
import { PlatformModulesResponse } from './models/platform-modules-response';

/**
 * The modules this installation runs (deploy what you need): the console shows only features whose module is
 * deployed. Loaded once from GET /api/platform/modules. Until the answer arrives, and if the call fails (an older
 * gateway), every module counts as deployed, so nothing is hidden by mistake; the server still answers 404
 * (module_not_deployed) or 503 for a module that is not there.
 */
@Injectable({ providedIn: 'root' })
export class PlatformModules {
  private readonly http = inject(HttpClient);
  private readonly response = signal<PlatformModulesResponse | null>(null);
  private loading: Promise<void> | null = null;

  /** Names of the deployed modules, or null when every module is deployed (or not known yet). */
  readonly deployed = computed<ReadonlySet<string> | null>(() => {
    const r = this.response();
    return !r || r.everything ? null : new Set(r.modules.filter(m => m.deployed).map(m => m.name));
  });

  /** The catalogue with each module's state (empty until loaded). */
  readonly modules = computed(() => this.response()?.modules ?? []);

  constructor() {
    void this.load();
  }

  /** Resolves once the list is known (or the call failed). Safe to call repeatedly. */
  load(): Promise<void> {
    this.loading ??= firstValueFrom(this.http.get<PlatformModulesResponse>(API.platform.modules))
      .then(r => this.response.set(r))
      .catch(() => this.response.set(null));
    return this.loading;
  }

  /** Whether a module runs. Reactive: read it in templates or computed() and it updates when the list loads. */
  has(name: string): boolean {
    const set = this.deployed();
    return set === null || set.has(name);
  }

  /** Whether every module in the list runs (an item that needs none is always shown). */
  hasAll(names: readonly string[] | undefined): boolean {
    return !names?.length || names.every(n => this.has(n));
  }
}
