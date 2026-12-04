export interface SessionPolicy {
  idleTimeoutMinutes: number;
  absoluteLifetimeHours: number;
  rememberMeDays: number;
  maxSessionsPerUser: number;
}
