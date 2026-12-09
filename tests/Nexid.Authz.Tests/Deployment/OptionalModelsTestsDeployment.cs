using System.Net;
using System.Text;
using Nexid.Authz.Clients;
using Nexid.Authz.SharedKernel;
using Nexid.Common.Deployment;

namespace Nexid.Authz.Tests.Deployment;

/// <summary>
/// Groups is optional: without the Groups service (Nexid:Modules) the decision point asks for no group facts and the
/// engines evaluate direct assignments only: no error, no wait, no call.
/// </summary>
public sealed class OptionalModelsTestsDeployment
{
    private sealed class NamesHandler : HttpMessageHandler
    {
        public int Sent { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Sent++;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""{"names":["from-service"],"revision":1}""", Encoding.UTF8, "application/json"),
            });
        }
    }

    private static (SubjectFactsClient Client, NamesHandler Groups, NamesHandler Roles) Facts(string modules)
    {
        var groups = new NamesHandler();
        var roles = new NamesHandler();
        var client = new SubjectFactsClient(
            new GroupsFactsClient(new HttpClient(groups) { BaseAddress = new Uri("http://authz-groups/") }),
            new RolesFactsClient(new HttpClient(roles) { BaseAddress = new Uri("http://authz-rbac/") }),
            DeployedModulesDeployment.Parse(modules));
        return (client, groups, roles);
    }

    private static readonly SubjectKey Alice = SubjectKey.Parse("user:alice");

    [Fact]
    public async Task Without_groups_no_group_is_asked_for_and_roles_still_resolve()
    {
        var (client, groups, roles) = Facts("authz-rbac");
        Assert.Empty(await client.GroupsOfAsync(Alice, null, TestContext.Current.CancellationToken));
        Assert.Equal(new[] { "from-service" }, await client.RolesOfAsync(Alice, [], null, TestContext.Current.CancellationToken));
        Assert.Equal(0, groups.Sent);
        Assert.Equal(1, roles.Sent);
    }

    [Fact]
    public async Task Without_rbac_no_role_is_asked_for()
    {
        var (client, groups, roles) = Facts("authz-groups,authz-abac");
        Assert.Equal(new[] { "from-service" }, await client.GroupsOfAsync(Alice, null, TestContext.Current.CancellationToken));
        Assert.Empty(await client.RolesOfAsync(Alice, [], null, TestContext.Current.CancellationToken));
        Assert.Equal(1, groups.Sent);
        Assert.Equal(0, roles.Sent);
    }

    [Fact]
    public async Task With_everything_both_services_are_asked()
    {
        var (client, groups, roles) = Facts("*");
        await client.GroupsOfAsync(Alice, null, TestContext.Current.CancellationToken);
        await client.RolesOfAsync(Alice, [], null, TestContext.Current.CancellationToken);
        Assert.Equal(1, groups.Sent);
        Assert.Equal(1, roles.Sent);
    }
}
