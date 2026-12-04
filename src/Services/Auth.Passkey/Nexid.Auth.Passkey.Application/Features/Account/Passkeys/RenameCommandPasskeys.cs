using System.Text.Json.Nodes;
using Nexid.Auth.Passkey.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Passkey.Application.Features.Account.Passkeys;

/// <summary>PATCH <c>/api/account/passkeys/{id:guid}</c>: Rename a passkey.</summary>
public sealed record RenameCommandPasskeys(Guid Id, RenamePasskeyRequestContracts Req) : ICommandCqrs<OutcomeCqrs>;
