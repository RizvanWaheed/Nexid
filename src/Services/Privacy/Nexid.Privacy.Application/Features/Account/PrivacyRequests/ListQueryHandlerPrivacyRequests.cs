using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Common.Cqrs;
using Nexid.Auth.Security;
using Nexid.Privacy.Application.Abstractions;
using Nexid.Privacy.Application.Contracts;

namespace Nexid.Privacy.Application.Features.Account.PrivacyRequests;

/// <summary>Handles <see cref="ListQueryPrivacyRequests"/> (GET <c>/api/account/privacy/requests</c>: List my privacy requests).</summary>
public sealed class ListQueryHandlerPrivacyRequests(ICurrentUserSecurity me, [FromKeyedServices(DataSourcesCqrs.Read)] IPrivacyDbContextAbstractions db) : IQueryHandlerCqrs<ListQueryPrivacyRequests, List<MyDsarViewContracts>>
{
    public async Task<List<MyDsarViewContracts>> HandleAsync(ListQueryPrivacyRequests query, CancellationToken ct)
    {
        return await db.Requests.AsNoTracking().Where(r => r.UserId == me.UserId).OrderByDescending(r => r.ReceivedAt)
                .Select(r => new MyDsarViewContracts(r.Id, r.Type, r.Status, r.ReceivedAt, r.DueAt, r.CompletedAt, r.ResolutionNotes, r.ExportJson != null))
                .ToListAsync(ct);
    }
}
