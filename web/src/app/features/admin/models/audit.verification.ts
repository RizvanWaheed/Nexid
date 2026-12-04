export interface Verification {
  valid: boolean;
  eventsChecked: number;
  firstInvalidSequence: number | null;
  reason: string | null;
}
