/** The user's e-mail, SMS and push second factors (otp service). */
export interface OtpStatus {
  email: { available: boolean; enabled: boolean; address: string | null; addressConfirmed: boolean };
  sms: { available: boolean; enabled: boolean; phone: string | null; allowedCountryCodes: string[] };
  push: {
    available: boolean;
    devices: { id: string; name: string; platform: string; createdAt: string; lastUsedAt: string | null }[];
  };
}
