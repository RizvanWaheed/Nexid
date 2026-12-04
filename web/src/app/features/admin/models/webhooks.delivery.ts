export interface Delivery {
  id: string;
  status: string;
  attempts: number;
  nextAttemptAt: string;
  deliveredAt: string | null;
  lastStatusCode: number | null;
  lastError: string | null;
  eventType: string;
  sequence: number;
}
