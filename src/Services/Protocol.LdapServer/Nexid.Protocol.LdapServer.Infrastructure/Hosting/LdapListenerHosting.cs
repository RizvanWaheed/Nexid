using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography.X509Certificates;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Nexid.Protocol.LdapServer.Infrastructure.Hosting;

/// <summary>Accepts LDAP (389) and LDAPS (636) connections; ports are the container-internal ones from <see cref="LdapServerOptionsHosting"/>.</summary>
public sealed class LdapListenerHosting(IOptions<LdapServerOptionsHosting> options, IServiceScopeFactory scopes, ILogger<LdapListenerHosting> logger) : BackgroundService
{
    private readonly SemaphoreSlim _slots = new(options.Value.MaxConnections);

    public static X509Certificate2? LoadCertificate(LdapServerOptionsHosting o) =>
        string.IsNullOrEmpty(o.CertificatePath) ? null : X509CertificateLoader.LoadPkcs12FromFile(o.CertificatePath, o.CertificatePassword);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var o = options.Value;
        var certificate = LoadCertificate(o);
        var loops = new List<Task>();
        if (o.Port is int port) loops.Add(AcceptAsync(port, implicitTls: false, certificate, stoppingToken));
        if (o.TlsPort is int tlsPort)
        {
            if (certificate is null) logger.LogWarning("LDAPS port {Port} not started: no certificate configured ({Section}:CertificatePath)", tlsPort, LdapServerOptionsHosting.Section);
            else loops.Add(AcceptAsync(tlsPort, implicitTls: true, certificate, stoppingToken));
        }
        await Task.WhenAll(loops);
    }

    private async Task AcceptAsync(int port, bool implicitTls, X509Certificate2? certificate, CancellationToken ct)
    {
        var listener = new TcpListener(IPAddress.IPv6Any, port);
        listener.Server.DualMode = true;
        listener.Start(backlog: 512);
        logger.LogInformation("LDAP{Tls} listening on port {Port}", implicitTls ? "S" : "", port);
        try
        {
            while (!ct.IsCancellationRequested)
            {
                var client = await listener.AcceptTcpClientAsync(ct);
                client.NoDelay = true;
                if (!await _slots.WaitAsync(0, ct))
                {
                    client.Dispose(); // over capacity: refuse rather than queue
                    continue;
                }
                var handler = new LdapConnectionHandlerHosting(client, implicitTls, certificate, options.Value, scopes, logger);
                _ = Task.Run(async () =>
                {
                    try
                    {
                        await handler.RunAsync(ct);
                    }
                    finally
                    {
                        _slots.Release();
                    }
                }, CancellationToken.None);
            }
        }
        catch (OperationCanceledException)
        {
        }
        finally
        {
            listener.Stop();
        }
    }
}
