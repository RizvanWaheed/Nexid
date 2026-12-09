namespace Nexid.Auth.Otp.Application.Contracts;

public sealed record OtpStatusViewContracts(EmailFactorViewContracts Email, SmsFactorViewContracts Sms, PushFactorViewContracts Push);
