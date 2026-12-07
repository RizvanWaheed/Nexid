export interface NavItem {
  path: string;
  label: string;
  exact?: boolean;
  /** Module the page needs (Nexid:Modules); the item is hidden when it is not deployed. */
  module?: string;
}
