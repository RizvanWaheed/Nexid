/** Result of enabling TOTP. During forced enrolment (pendingToken set) the assertion completes the sign-in. */
export interface TotpEnrolled {
  recoveryCodes: string[];
  assertion: string | null;
}
