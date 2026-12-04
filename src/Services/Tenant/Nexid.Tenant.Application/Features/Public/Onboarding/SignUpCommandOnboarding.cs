using Microsoft.Extensions.Options;
using Nexid.Common.Cqrs;
using Nexid.Tenant.Application.Contracts;

namespace Nexid.Tenant.Application.Features.Public.Onboarding;

/// <summary>POST <c>/api/onboarding/signup</c>: Sign up a new organisation.</summary>
public sealed record SignUpCommandOnboarding(SignupRequestContracts Req) : ICommandCqrs<OutcomeCqrs>;
