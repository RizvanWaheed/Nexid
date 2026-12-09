/** A data region of the installation a new organisation can be created in. */
export interface Region {
  code: string;
  name: string;
  publicOrigin: string | null;
  current: boolean;
}
