export interface CatalogItem {
  id: string;
  name: string;
  description: string | null;
  maxDurationDays: number | null;
  application: string | null;
  kind: 'app_role' | 'group';
}
