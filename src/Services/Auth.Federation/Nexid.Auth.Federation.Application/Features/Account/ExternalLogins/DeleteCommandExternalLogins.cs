using Nexid.Common.Cqrs;

namespace Nexid.Auth.Federation.Application.Features.Account.ExternalLogins;

/// <summary>DELETE <c>/api/account/external-logins/{id:guid}</c>: Delete external login.</summary>
public sealed record DeleteCommandExternalLogins(Guid Id) : ICommandCqrs<OutcomeCqrs>;
