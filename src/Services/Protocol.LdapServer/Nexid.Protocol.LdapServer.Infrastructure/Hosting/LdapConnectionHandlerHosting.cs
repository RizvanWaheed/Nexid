using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Nexid.Protocol.LdapServer.Application.Contracts;
using Nexid.Protocol.LdapServer.Application.Services;
using Nexid.Protocol.LdapServer.Domain;
using Nexid.Protocol.LdapServer.Infrastructure.Protocol;

namespace Nexid.Protocol.LdapServer.Infrastructure.Hosting;

/// <summary>One client connection: framing, TLS (implicit or StartTLS), and dispatch of each operation in its own DI scope.</summary>
public sealed class LdapConnectionHandlerHosting(TcpClient client, bool implicitTls, X509Certificate2? certificate, LdapServerOptionsHosting options, IServiceScopeFactory scopes,
    ILogger logger)
{
    private Stream _stream = client.GetStream();

    public async Task RunAsync(CancellationToken stoppingToken)
    {
        var remote = client.Client.RemoteEndPoint?.ToString() ?? "unknown";
        var state = new LdapConnectionStateContracts { RemoteAddress = remote };
        try
        {
            if (implicitTls)
            {
                await UpgradeAsync(stoppingToken);
                state.IsSecure = true;
            }

            while (!stoppingToken.IsCancellationRequested)
            {
                using var idle = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
                idle.CancelAfter(TimeSpan.FromSeconds(options.IdleTimeoutSeconds));
                var pdu = await LdapFramingProtocol.ReadPduAsync(_stream, options.MaxMessageBytes, idle.Token);
                if (pdu is null) break;

                LdapMessageContracts message;
                try
                {
                    message = LdapCodecProtocol.Decode(pdu);
                }
                catch (LdapProtocolExceptionProtocol ex)
                {
                    await WriteAsync(LdapCodecProtocol.Disconnection(ex.Message), stoppingToken);
                    break;
                }

                if (message.Operation is LdapUnbindRequestContracts) break;
                if (message.Operation is LdapAbandonRequestContracts) continue; // operations complete synchronously; nothing to abandon

                if (message.Operation is LdapExtendedRequestContracts { Oid: LdapExtendedRequestContracts.StartTls })
                {
                    var refuse = state.IsSecure ? "TLS is already active." : certificate is null ? "TLS is not configured." : null;
                    await WriteAsync(LdapCodecProtocol.ExtendedResponse(message.MessageId, new LdapExtendedResponseContracts(
                        refuse is null ? LdapOperationResultContracts.Success : LdapOperationResultContracts.Error(state.IsSecure ? LdapResultCode.OperationsError : LdapResultCode.Unavailable, refuse),
                        LdapExtendedRequestContracts.StartTls, null)), stoppingToken);
                    if (refuse is null)
                    {
                        await UpgradeAsync(stoppingToken);
                        state.IsSecure = true;
                        state.Reset();
                    }
                    continue;
                }

                if (message.Controls.Any(c => c.Critical && c.Oid != LdapControlContracts.PagedResults))
                {
                    await WriteAsync(Unsupported(message), stoppingToken);
                    continue;
                }

                foreach (var response in await DispatchAsync(state, message, stoppingToken)) await WriteAsync(response, stoppingToken);
                if (state.FailedBinds >= options.MaxFailedBinds)
                {
                    await WriteAsync(LdapCodecProtocol.Disconnection("Too many failed binds."), stoppingToken);
                    break;
                }
            }
        }
        catch (Exception ex) when (ex is OperationCanceledException or IOException or AuthenticationException or LdapProtocolExceptionProtocol or ObjectDisposedException)
        {
            logger.LogDebug(ex, "LDAP connection from {Remote} closed", remote);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "LDAP connection from {Remote} failed", remote);
            try
            {
                await WriteAsync(LdapCodecProtocol.Disconnection("Internal error."), CancellationToken.None);
            }
            catch (Exception)
            {
                // the peer is gone
            }
        }
        finally
        {
            await _stream.DisposeAsync();
            client.Dispose();
        }
    }

    private async Task<IReadOnlyList<byte[]>> DispatchAsync(LdapConnectionStateContracts state, LdapMessageContracts message, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var sp = scope.ServiceProvider;
        var id = message.MessageId;
        switch (message.Operation)
        {
            case LdapBindRequestContracts bind:
            {
                var result = await sp.GetRequiredService<LdapBindHandlerServices>().BindAsync(state, bind, ct);
                if (result.Code == LdapResultCode.InvalidCredentials) await Task.Delay(TimeSpan.FromMilliseconds(750), ct); // slows online guessing
                return [LdapCodecProtocol.BindResponse(id, result)];
            }
            case LdapSearchRequestContracts search:
            {
                var request = search with { Paging = LdapCodecProtocol.ReadPaging(message.Controls) };
                var response = await sp.GetRequiredService<LdapSearchHandlerServices>().SearchAsync(state, request, ct);
                var output = new List<byte[]>(response.Entries.Count + 1);
                output.AddRange(response.Entries.Select(e => LdapCodecProtocol.SearchEntry(id, e)));
                output.Add(LdapCodecProtocol.SearchDone(id, response.Done, response.PagingCookie));
                return output;
            }
            case LdapCompareRequestContracts compare:
                return [LdapCodecProtocol.CompareResponse(id, await sp.GetRequiredService<LdapSearchHandlerServices>().CompareAsync(state, compare, ct))];
            case LdapExtendedRequestContracts extended:
                return [LdapCodecProtocol.ExtendedResponse(id, sp.GetRequiredService<LdapExtendedHandlerServices>().Handle(state, extended))];
            case LdapUnsupportedRequestContracts unsupported:
                return LdapCodecProtocol.Refusal(id, unsupported.ApplicationTag) is { } refusal ? [refusal] : [LdapCodecProtocol.Disconnection("Unsupported operation.")];
            default:
                return [];
        }
    }

    private static byte[] Unsupported(LdapMessageContracts message) => message.Operation switch
    {
        LdapSearchRequestContracts => LdapCodecProtocol.SearchDone(message.MessageId,
            LdapOperationResultContracts.Error(LdapResultCode.UnavailableCriticalExtension, "Unsupported critical control."), null),
        LdapBindRequestContracts => LdapCodecProtocol.BindResponse(message.MessageId,
            LdapOperationResultContracts.Error(LdapResultCode.UnavailableCriticalExtension, "Unsupported critical control.")),
        _ => LdapCodecProtocol.ExtendedResponse(message.MessageId, new LdapExtendedResponseContracts(
            LdapOperationResultContracts.Error(LdapResultCode.UnavailableCriticalExtension, "Unsupported critical control."), null, null)),
    };

    private async Task UpgradeAsync(CancellationToken ct)
    {
        var ssl = new SslStream(_stream, leaveInnerStreamOpen: false);
        await ssl.AuthenticateAsServerAsync(new SslServerAuthenticationOptions
        {
            ServerCertificate = certificate,
            EnabledSslProtocols = SslProtocols.Tls12 | SslProtocols.Tls13,
            ClientCertificateRequired = false,
        }, ct);
        _stream = ssl;
    }

    private async Task WriteAsync(byte[] data, CancellationToken ct)
    {
        await _stream.WriteAsync(data, ct);
        await _stream.FlushAsync(ct);
    }
}
