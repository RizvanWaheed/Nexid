export interface GroupRow {
  id: string;
  name: string;
  description: string | null;
  source: string;
  requestable: boolean;
  members: number;
}
