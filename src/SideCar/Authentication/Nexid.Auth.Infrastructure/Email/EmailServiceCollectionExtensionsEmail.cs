using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Nexid.Auth.Email;

public static class EmailServiceCollectionExtensionsEmail
{
    public static IServiceCollection AddNexidEmail(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<SmtpOptionsEmail>(configuration.GetSection(SmtpOptionsEmail.Section));
        services.AddSingleton<INexidEmailSenderEmail, SmtpEmailSenderEmail>();
        return services;
    }
}
