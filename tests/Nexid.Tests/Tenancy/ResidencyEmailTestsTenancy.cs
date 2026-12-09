using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Nexid.Auth;
using Nexid.Auth.Email;
using Nexid.Auth.SharedKernel;
using Nexid.Auth.Tenancy;

namespace Nexid.Tests.Tenancy;

/// <summary>E-mail of an organisation that restricts transfers leaves only through an SMTP relay declared in its region.</summary>
public sealed class ResidencyEmailTestsTenancy
{
    private sealed class CountingLogger<T> : ILogger<T>
    {
        public int Entries { get; private set; }
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) => Entries++;
    }

    private static async Task<int> SentAsync(bool restrict, params string[] processors)
    {
        // Without an SMTP host the relay logs the message instead of sending it: one log entry = one message handed to SMTP.
        var smtpLog = new CountingLogger<SmtpEmailSenderEmail>();
        var smtp = new SmtpEmailSenderEmail(Options.Create(new SmtpOptionsEmail()), smtpLog);
        var tenancy = new TenantContextTenancy();
        tenancy.Set(new TenantInfoTenancy(Guid.NewGuid(), "acme", "Acme", null, SubscriptionPlanDomain.Free, TenantStatusDomain.Active, new(), new(), new(), new(),
            Residency: new DataResidencyPolicyDomain { Region = "eu", RestrictTransfers = restrict }));
        var nexid = Options.Create(new NexidOptions { Residency = new ResidencyOptions { Region = "eu", ProcessorsInRegion = [.. processors] } });
        var sender = new ResidencyEmailSenderEmail(smtp, tenancy, nexid, NullLogger<ResidencyEmailSenderEmail>.Instance);
        await sender.SendAsync("alice@example.com", "Subject", "<p>Body</p>");
        return smtpLog.Entries;
    }

    [Fact]
    public async Task Unrestricted_organisations_send_through_any_relay() => Assert.Equal(1, await SentAsync(restrict: false));

    [Fact]
    public async Task Restricted_organisations_send_through_a_relay_in_the_region() => Assert.Equal(1, await SentAsync(restrict: true, "email"));

    [Fact]
    public async Task Restricted_organisations_send_nothing_through_a_relay_outside_the_region() => Assert.Equal(0, await SentAsync(restrict: true, "sms"));
}
