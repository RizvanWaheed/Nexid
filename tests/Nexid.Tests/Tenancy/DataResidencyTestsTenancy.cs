using Nexid.Auth;
using Nexid.Auth.SharedKernel;
using Nexid.Auth.Tenancy;

namespace Nexid.Tests.Tenancy;

/// <summary>Data residency: organisations are served only in their region, and restricted ones send data only to allowed places.</summary>
public sealed class DataResidencyTestsTenancy
{
    private static ResidencyOptions Installation(string? region, params string[] processors) => new()
    {
        Region = region,
        ProcessorsInRegion = [.. processors],
        Regions = { ["eu"] = new() { Name = "Europe", PublicOrigin = "https://eu.id.example.com/" }, ["us"] = new() { Name = "United States", PublicOrigin = "" } },
    };

    private static TenantInfoTenancy Organisation(DataResidencyPolicyDomain? residency) =>
        new(Guid.NewGuid(), "acme", "Acme", null, SubscriptionPlanDomain.Free, TenantStatusDomain.Active, new(), new(), new(), new(), Residency: residency);

    [Theory]
    [InlineData(null, "eu", false)]   // single-region installation: everyone is served
    [InlineData("eu", null, false)]   // organisations created before residency are served
    [InlineData("eu", "eu", false)]
    [InlineData("eu", "EU", false)]
    [InlineData("eu", "us", true)]
    public void Organisations_from_another_region_are_misplaced(string? installation, string? tenant, bool misplaced) =>
        Assert.Equal(misplaced, ResidencyGuardTenancy.Misplaced(Installation(installation), tenant));

    [Fact]
    public void Regions_publish_their_origin()
    {
        var options = Installation("eu");
        Assert.Equal("https://eu.id.example.com", options.OriginOf("eu"));
        Assert.Null(options.OriginOf("us"));
        Assert.Null(options.OriginOf("ap"));
        Assert.Null(options.OriginOf(null));
    }

    [Fact]
    public void Only_restricted_organisations_are_limited_to_processors_in_the_region()
    {
        var installation = Installation("eu", "email", " SMS ");
        Assert.True(ResidencyGuardTenancy.MayUseProcessor(installation, Organisation(null), "push"));
        var restricted = Organisation(new DataResidencyPolicyDomain { Region = "eu", RestrictTransfers = true });
        Assert.True(ResidencyGuardTenancy.MayUseProcessor(installation, restricted, "email"));
        Assert.True(ResidencyGuardTenancy.MayUseProcessor(installation, restricted, "sms"));
        Assert.False(ResidencyGuardTenancy.MayUseProcessor(installation, restricted, "push"));
    }

    [Theory]
    [InlineData(false, "siem.anywhere.io", true)]
    [InlineData(true, "siem.example.eu", true)]
    [InlineData(true, "SIEM.Example.EU.", true)]
    [InlineData(true, "ingest.logs.example.eu", true)]
    [InlineData(true, "example.eu.evil.io", false)]
    [InlineData(true, "notexample.eu", false)]
    [InlineData(true, "siem.anywhere.io", false)]
    public void Transfers_go_only_to_allowed_hosts_when_restricted(bool restrict, string host, bool allowed)
    {
        var policy = new DataResidencyPolicyDomain { RestrictTransfers = restrict, AllowedTransferHosts = ["siem.example.eu", "logs.example.eu", " "] };
        Assert.Equal(allowed, policy.AllowsHost(host));
    }
}
