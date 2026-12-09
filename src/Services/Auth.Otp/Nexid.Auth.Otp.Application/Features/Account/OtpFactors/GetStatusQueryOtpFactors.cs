using Nexid.Auth.Otp.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Otp.Application.Features.Account.OtpFactors;

/// <summary>GET <c>/api/account/otp</c>: The user's e-mail, SMS and push second factors.</summary>
public sealed record GetStatusQueryOtpFactors : IQueryCqrs<OtpStatusViewContracts>;
