using Nexid.Common.Cqrs;
using Nexid.Tenant.Application.Contracts;

namespace Nexid.Tenant.Application.Features.Admin.DomainRoutes;

/// <summary>POST <c>/api/admin/tenant/domains/{id:guid}/verify</c>: Check the DNS TXT record that proves ownership of the domain.</summary>
public sealed record VerifyCommandDomainRoutes(Guid Id) : ICommandCqrs<OutcomeCqrs>;
