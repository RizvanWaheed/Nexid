export interface AppRole {
  id: string;
  name: string;
  description: string | null;
  requestable: boolean;
  maxDurationDays: number | null;
  privileged: boolean;
}
