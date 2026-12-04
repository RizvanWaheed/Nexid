using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Ldap.Application.Abstractions;
using Nexid.Auth.Ldap.Application.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Ldap.Application.Features.Admin.LdapConnectors;

/// <summary>Handles <see cref="TestCommandLdapConnectors"/> (POST <c>/api/admin/ldap/{id:guid}/test</c>: Test the connection).</summary>
public sealed class TestCommandHandlerLdapConnectors(ILdapDbContextAbstractions db, ILdapDirectoryClientAbstractions client) : ICommandHandlerCqrs<TestCommandLdapConnectors, LdapTestResultContracts>
{
    public async Task<LdapTestResultContracts> HandleAsync(TestCommandLdapConnectors command, CancellationToken ct)
    {
        var id = command.Id;
        var connector = await db.Connectors.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, ct) ?? throw new NotFoundExceptionDomain("LDAP connector");
        var (ok, message, sample) = await client.TestAsync(connector, ct);
        return new LdapTestResultContracts(ok, message, sample);
    }
}
