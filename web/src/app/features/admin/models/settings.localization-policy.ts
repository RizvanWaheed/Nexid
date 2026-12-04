/** Languages the organisation offers; an empty supportedLocales list offers every shipped language. */
export interface LocalizationPolicy {
  defaultLocale: string;
  supportedLocales: string[];
}
