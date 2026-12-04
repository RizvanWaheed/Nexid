using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Contracts;

namespace Nexid.Directory.Application.Features.Account.Profile;

/// <summary>PUT <c>/api/account/me</c>: Update my profile.</summary>
public sealed record UpdateCommandProfile(ProfileUpdateRequestContracts Input) : ICommandCqrs<OutcomeCqrs>;
