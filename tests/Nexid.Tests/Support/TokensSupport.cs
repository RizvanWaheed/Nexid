using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Nexid.Auth.Security;

namespace Nexid.Tests.Support;

public static class TokensSupport
{
    /// <summary>Token service of a given microservice, all sharing the Development key (as in a real deployment).</summary>
    public static InternalTokenServiceSecurity For(string service) =>
        new(Options.Create(new InternalTokenOptionsSecurity { Service = service }), new TestHostEnvironmentSupport(), TimeProvider.System,
            NullLogger<InternalTokenServiceSecurity>.Instance);
}
