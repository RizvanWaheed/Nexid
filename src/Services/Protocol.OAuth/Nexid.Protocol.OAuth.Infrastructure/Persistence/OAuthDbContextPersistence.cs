using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Persistence;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.OAuth.Application.Abstractions;
using Nexid.Protocol.OAuth.Domain;
using Nexid.Protocols.OpenIddict;

namespace Nexid.Protocol.OAuth.Infrastructure.Persistence;

/// <summary>Owner of the "oauth" schema: OpenIddict stores + client links. The OIDC service maps the OpenIddict tables only.</summary>
public sealed class OAuthDbContextPersistence(DbContextOptions<OAuthDbContextPersistence> options, ITenantContextTenancy tenant) : ServiceDbContextPersistence(options, tenant), IOAuthDbContextAbstractions
{
    public override string Schema => NexidScopes.StoreSchema;

    public DbSet<OAuthClient> Clients => Set<OAuthClient>();
    public DbSet<ApiResource> ApiResources => Set<ApiResource>();
    public DbSet<RegistrationPolicy> RegistrationPolicies => Set<RegistrationPolicy>();
    public DbSet<InitialAccessToken> InitialAccessTokens => Set<InitialAccessToken>();
    public DbSet<CibaRequest> CibaRequests => Set<CibaRequest>();
    public DbSet<CibaPolicy> CibaPolicies => Set<CibaPolicy>();
    public DbSet<CibaUserCode> CibaUserCodes => Set<CibaUserCode>();

    protected override void ConfigureModel(ModelBuilder b)
    {
        b.UseOpenIddict<Guid>();
        b.Entity<OAuthClient>(e =>
        {
            e.ToTable("Clients");
            e.Property(x => x.ClientId).HasMaxLength(128);
            e.Property(x => x.Source).HasMaxLength(8);
            e.Property(x => x.RegistrationTokenHash).HasMaxLength(64);
            e.Property(x => x.CibaDeliveryMode).HasMaxLength(8);
            e.Property(x => x.CibaNotificationEndpoint).HasMaxLength(512);
            e.HasIndex(x => x.ClientId).IsUnique();
            e.HasIndex(x => x.ApplicationId).IsUnique();
            e.Ignore(x => x.IsConfidential);
            e.Ignore(x => x.Protocol);
        });
        b.Entity<ApiResource>(e =>
        {
            e.ToTable("ApiResources");
            e.Property(x => x.Identifier).HasMaxLength(512);
            e.Property(x => x.Name).HasMaxLength(200);
            e.Property(x => x.Description).HasMaxLength(1000);
            e.HasIndex(x => new { x.TenantId, x.Identifier }).IsUnique();
        });
        b.Entity<RegistrationPolicy>(e =>
        {
            e.ToTable("RegistrationPolicies");
            e.Property(x => x.Mode).HasMaxLength(8);
            e.HasIndex(x => x.TenantId).IsUnique();
        });
        b.Entity<InitialAccessToken>(e =>
        {
            e.ToTable("InitialAccessTokens");
            e.Property(x => x.Name).HasMaxLength(200);
            e.Property(x => x.TokenHash).HasMaxLength(64);
            e.HasIndex(x => x.TokenHash).IsUnique();
        });
        b.Entity<CibaRequest>(e =>
        {
            e.ToTable("CibaRequests");
            e.Property(x => x.AuthReqIdHash).HasMaxLength(64);
            e.Property(x => x.ClientId).HasMaxLength(128);
            e.Property(x => x.Resource).HasMaxLength(512);
            e.Property(x => x.BindingMessage).HasMaxLength(CibaRules.MaxBindingMessage);
            e.Property(x => x.AcrValues).HasMaxLength(256);
            e.Property(x => x.DeliveryMode).HasMaxLength(8);
            e.Property(x => x.NotificationTokenProtected).HasMaxLength(2048);
            e.Property(x => x.AuthReqIdProtected).HasMaxLength(2048);
            e.Property(x => x.Status).HasMaxLength(16);
            e.Property(x => x.DecidedVia).HasMaxLength(16);
            e.HasIndex(x => x.AuthReqIdHash).IsUnique();
            e.HasIndex(x => new { x.UserId, x.Status });
            e.HasIndex(x => x.ExpiresAt);
        });
        b.Entity<CibaPolicy>(e =>
        {
            e.ToTable("CibaPolicies");
            e.HasIndex(x => x.TenantId).IsUnique();
        });
        b.Entity<CibaUserCode>(e =>
        {
            e.ToTable("CibaUserCodes");
            e.Property(x => x.CodeHash).HasMaxLength(200);
            e.HasIndex(x => new { x.TenantId, x.UserId }).IsUnique();
        });
    }
}
