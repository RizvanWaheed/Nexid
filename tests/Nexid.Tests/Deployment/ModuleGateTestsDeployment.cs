using System.Net;
using Nexid.Common.Deployment;

namespace Nexid.Tests.Deployment;

/// <summary>A call to a module that is not deployed fails at once: no request, no token, no retries.</summary>
public sealed class ModuleGateTestsDeployment
{
    private sealed class CountingHandler : HttpMessageHandler
    {
        public int Sent { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Sent++;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        }
    }

    private static (HttpMessageInvoker Client, CountingHandler Inner) Client(string modules, string target)
    {
        var inner = new CountingHandler();
        var gate = new ModuleGateHandlerDeployment(DeployedModulesDeployment.Parse(modules), target) { InnerHandler = inner };
        return (new HttpMessageInvoker(gate), inner);
    }

    [Fact]
    public async Task A_module_that_is_not_deployed_fails_without_sending()
    {
        var (client, inner) = Client("totp", "saml");
        var error = await Assert.ThrowsAsync<ModuleNotDeployedExceptionDeployment>(() =>
            client.SendAsync(new HttpRequestMessage(HttpMethod.Get, "http://saml/internal/x"), TestContext.Current.CancellationToken));
        Assert.Equal("saml", error.Module);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, error.StatusCode);
        Assert.IsAssignableFrom<HttpRequestException>(error); // callers that handle HttpRequestException keep working
        Assert.Equal(0, inner.Sent);
    }

    [Theory]
    [InlineData("totp", "totp")]
    [InlineData("totp", "directory")] // core
    [InlineData("oidc", "oauth")]     // required by oidc
    [InlineData("*", "saml")]
    public async Task A_deployed_module_is_called(string modules, string target)
    {
        var (client, inner) = Client(modules, target);
        using var response = await client.SendAsync(new HttpRequestMessage(HttpMethod.Get, $"http://{target}/x"), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(1, inner.Sent);
    }
}
