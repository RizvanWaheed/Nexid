using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Ldap.Application.Abstractions;
using Nexid.Auth.Ldap.Domain;
using Nexid.Auth.Persistence;
using Nexid.Auth.Tenancy;
using Nexid.Common.Persistence;

namespace Nexid.Auth.Ldap.Infrastructure.Persistence;

public sealed class LdapDbContextPersistence(DbContextOptions<LdapDbContextPersistence> options, ITenantContextTenancy tenant) : ServiceDbContextPersistence(options, tenant), ILdapDbContextAbstractions
{
    public const string SchemaName = "ldap";
    public override string Schema => SchemaName;

    public DbSet<LdapConnector> Connectors => Set<LdapConnector>();

    protected override void ConfigureModel(ModelBuilder b) =>
        b.Entity<LdapConnector>(e => e.OwnsJson(x => x.AttributeMap, Dialect));
}
