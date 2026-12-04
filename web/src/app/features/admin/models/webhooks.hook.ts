export interface Hook {
  id: string;
  name: string;
  url: string;
  format: 'Json' | 'Cef';
  eventPrefixes: string[];
  enabled: boolean;
  pending: number;
  failed: number;
  lastDelivered: string | null;
}
