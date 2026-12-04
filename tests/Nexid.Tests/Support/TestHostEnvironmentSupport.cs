using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace Nexid.Tests.Support;

public sealed class TestHostEnvironmentSupport(string environment = "Development") : IHostEnvironment
{
    public string EnvironmentName { get; set; } = environment;
    public string ApplicationName { get; set; } = "Nexid.Tests";
    public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
    public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
}
