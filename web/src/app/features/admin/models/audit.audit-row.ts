export interface AuditRow {
  sequence: number;
  timestamp: string;
  eventType: string;
  outcome: string;
  actorType: string | null;
  actorId: string | null;
  actorDisplay: string | null;
  targetType: string | null;
  targetId: string | null;
  ipAddress: string | null;
  data: string | null;
  hash: string;
}
