using Nexid.Common.Cqrs;

namespace Nexid.Auth.Federation.Application.Features.Admin.IdentityProviders;

/// <summary>DELETE <c>/api/admin/identity-providers/{id:guid}</c>: Delete identity provider.</summary>
public sealed record DeleteCommandIdentityProviders(Guid Id) : ICommandCqrs<OutcomeCqrs>;
