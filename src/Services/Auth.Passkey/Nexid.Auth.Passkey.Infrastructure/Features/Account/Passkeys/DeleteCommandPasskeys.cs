using System.Text.Json.Nodes;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Passkey.Infrastructure.Features.Account.Passkeys;

/// <summary>DELETE <c>/api/account/passkeys/{id:guid}</c>: Delete passkey.</summary>
public sealed record DeleteCommandPasskeys(Guid Id) : ICommandCqrs<OutcomeCqrs>;
