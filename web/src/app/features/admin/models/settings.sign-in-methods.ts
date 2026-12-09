/** E-mail, SMS, push and passwordless sign-in methods of the organisation (otp module). */
export interface SignInMethods {
  emailMfa: boolean;
  smsMfa: boolean;
  pushMfa: boolean;
  magicLinks: boolean;
  emailCodes: boolean;
  magicLinkSameBrowser: boolean;
  pushNumberMatching: boolean;
  smsCountryCodes: string[];
}
