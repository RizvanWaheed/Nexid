/** Data region and transfer rules of the organisation, with the installation's regions. */
export interface Residency {
  policy: { region: string | null; restrictTransfers: boolean; allowedTransferHosts: string[] };
  installationRegion: string | null;
  regions: { code: string; name: string; publicOrigin: string | null; current: boolean }[];
  processorsInRegion: string[];
}
