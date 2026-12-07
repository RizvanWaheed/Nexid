import { PlatformModule } from './platform-module';

/** Response of GET /api/platform/modules. */
export interface PlatformModulesResponse {
  /** True when Nexid:Modules is empty, "*" or "all": every module runs. */
  everything: boolean;
  modules: PlatformModule[];
}
