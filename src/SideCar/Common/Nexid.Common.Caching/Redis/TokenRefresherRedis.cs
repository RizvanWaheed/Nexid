using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace Nexid.Common.Caching.Redis;

/// <summary>
/// Keeps <see cref="ConfigurationOptions.Password"/> set to a current token: the multiplexer keeps the options instance it
/// was given and reads the password whenever it opens or re-opens a connection (the same mechanism
/// Microsoft.Azure.StackExchangeRedis uses for Microsoft Entra ID). Connections already open stay authenticated:
/// ElastiCache closes IAM connections after 12 hours and Memorystore keeps them; the multiplexer then reconnects with the
/// current token.
/// </summary>
public sealed class TokenRefresherRedis : IAsyncDisposable
{
    private readonly ConfigurationOptions _options;
    private readonly ICacheTokenSourceRedis _source;
    private readonly ILogger _logger;
    private readonly CancellationTokenSource _stop = new();
    private Task? _renewal;

    public TokenRefresherRedis(ConfigurationOptions options, ICacheTokenSourceRedis source, string? user, ILogger logger)
    {
        _options = options;
        _source = source;
        _logger = logger;
        if (!string.IsNullOrEmpty(user)) options.User = user;
    }

    /// <summary>Gets the first token (so the first connection can authenticate) and starts the renewal loop.</summary>
    public async Task StartAsync(CancellationToken ct)
    {
        _options.Password = await _source.GetTokenAsync(ct).ConfigureAwait(false);
        _renewal = RenewAsync(_stop.Token);
    }

    private async Task RenewAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(_source.RenewEvery);
        try
        {
            while (await timer.WaitForNextTickAsync(ct).ConfigureAwait(false))
            {
                try
                {
                    _options.Password = await _source.GetTokenAsync(ct).ConfigureAwait(false);
                }
                catch (Exception ex) when (!ct.IsCancellationRequested)
                {
                    _logger.LogWarning(ex, "Cache token renewal failed; the current token is kept and renewal is retried");
                }
            }
        }
        catch (OperationCanceledException) { }
    }

    public async ValueTask DisposeAsync()
    {
        await _stop.CancelAsync().ConfigureAwait(false);
        if (_renewal is not null) await _renewal.ConfigureAwait(false);
        _stop.Dispose();
    }
}
