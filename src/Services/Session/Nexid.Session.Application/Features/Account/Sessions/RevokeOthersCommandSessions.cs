using Nexid.Common.Cqrs;
using Nexid.Session.Application.Contracts;

namespace Nexid.Session.Application.Features.Account.Sessions;

/// <summary>POST <c>/api/account/sessions/revoke-others</c>: Sign out all other sessions.</summary>
public sealed record RevokeOthersCommandSessions : ICommandCqrs<RevokeCountResponseContracts>;
