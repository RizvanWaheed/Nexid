using System.Net;
using System.Net.Sockets;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Nexid.Protocol.Radius.Application.Contracts;
using Nexid.Protocol.Radius.Application.Services;
using Nexid.Protocol.Radius.Domain;
using Nexid.Protocol.Radius.Infrastructure.Protocol;

namespace Nexid.Protocol.Radius.Infrastructure.Hosting;

/// <summary>
/// UDP authentication server (RFC 2865). Unknown sources and malformed packets are dropped silently. Retransmissions
/// (same source, identifier and authenticator) are answered from a short cache without authenticating twice.
/// </summary>
public sealed class RadiusListenerHosting(IOptions<RadiusServerOptionsHosting> options, RadiusClientRegistryServices registry, IServiceScopeFactory scopes, IMemoryCache cache,
    ILogger<RadiusListenerHosting> logger) : BackgroundService
{
    private static readonly TimeSpan DuplicateWindow = TimeSpan.FromSeconds(30);
    private readonly SemaphoreSlim _slots = new(options.Value.MaxConcurrency);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var socket = new UdpClient(AddressFamily.InterNetworkV6);
        socket.Client.DualMode = true;
        socket.Client.Bind(new IPEndPoint(IPAddress.IPv6Any, options.Value.Port));
        var slots = _slots;
        logger.LogInformation("RADIUS authentication listening on UDP {Port}", options.Value.Port);

        while (!stoppingToken.IsCancellationRequested)
        {
            UdpReceiveResult datagram;
            try
            {
                datagram = await socket.ReceiveAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (SocketException ex)
            {
                logger.LogDebug(ex, "RADIUS receive failed");
                continue;
            }
            if (!slots.Wait(0)) continue; // overloaded: drop, the NAS retransmits
            _ = Task.Run(async () =>
            {
                try
                {
                    var response = await HandleAsync(datagram, stoppingToken);
                    if (response is not null) await socket.SendAsync(response, datagram.RemoteEndPoint, stoppingToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.LogError(ex, "RADIUS request from {Remote} failed", datagram.RemoteEndPoint);
                }
                finally
                {
                    slots.Release();
                }
            }, CancellationToken.None);
        }
    }

    private async Task<byte[]?> HandleAsync(UdpReceiveResult datagram, CancellationToken ct)
    {
        var client = await registry.FindAsync(datagram.RemoteEndPoint.Address, ct);
        if (client is null) return null;
        var packet = RadiusPacketProtocol.Parse(datagram.Buffer);
        if (packet is null) return null;

        var duplicateKey = ("radius-dup", client.Id, datagram.RemoteEndPoint.ToString(), packet.Identifier, Convert.ToHexString(packet.Authenticator));
        if (cache.TryGetValue(duplicateKey, out byte[]? previous)) return previous;

        var hasMessageAuthenticator = packet.Get(RadiusAttributeType.MessageAuthenticator) is not null;
        if ((client.RequireMessageAuthenticator || hasMessageAuthenticator) && !packet.VerifyMessageAuthenticator(client.Secret))
        {
            logger.LogWarning("RADIUS packet from {Client} dropped: missing or invalid Message-Authenticator", client.Name);
            return null;
        }

        byte[]? response = packet.Code switch
        {
            RadiusCode.StatusServer => RadiusPacketProtocol.Response(RadiusCode.AccessAccept, packet, [], client.Secret),
            RadiusCode.AccessRequest => await AccessRequestAsync(client, packet, datagram.RemoteEndPoint, ct),
            _ => null, // accounting is not offered on this port
        };
        if (response is not null) cache.Set(duplicateKey, response, DuplicateWindow);
        return response;
    }

    private async Task<byte[]> AccessRequestAsync(RadiusClientInfoContracts client, RadiusPacketProtocol packet, IPEndPoint remote, CancellationToken ct)
    {
        var userName = packet.GetString(RadiusAttributeType.UserName);
        if (packet.Get(RadiusAttributeType.ChapPassword) is not null || packet.Get(RadiusAttributeType.EapMessage) is not null)
            return Reply(client, packet, new RadiusDecisionContracts(RadiusDecisionKindContracts.Reject, "Only PAP is supported."));
        var password = packet.DecryptPassword(client.Secret);
        if (string.IsNullOrWhiteSpace(userName) || password is null) return Reply(client, packet, RadiusDecisionContracts.Reject());

        await using var scope = scopes.CreateAsyncScope();
        var decision = await scope.ServiceProvider.GetRequiredService<RadiusAuthenticatorServices>().AuthenticateAsync(client,
            new RadiusAccessRequestContracts(userName.Trim(), password, packet.Get(RadiusAttributeType.State), packet.GetString(RadiusAttributeType.NasIdentifier),
                packet.GetString(RadiusAttributeType.CallingStationId), remote.Address.ToString()), ct);
        return Reply(client, packet, decision);
    }

    private static byte[] Reply(RadiusClientInfoContracts client, RadiusPacketProtocol request, RadiusDecisionContracts decision)
    {
        var attributes = new List<RadiusAttributeProtocol>();
        if (decision.ReplyMessage is not null) attributes.AddRange(RadiusPacketProtocol.Text(RadiusAttributeType.ReplyMessage, decision.ReplyMessage));
        if (decision.State is not null) attributes.Add(new RadiusAttributeProtocol(RadiusAttributeType.State, decision.State));
        if (decision.Class is not null) attributes.AddRange(RadiusPacketProtocol.Text(RadiusAttributeType.Class, decision.Class));
        foreach (var filter in decision.FilterIds ?? []) attributes.AddRange(RadiusPacketProtocol.Text(RadiusAttributeType.FilterId, filter));
        var code = decision.Kind switch
        {
            RadiusDecisionKindContracts.Accept => RadiusCode.AccessAccept,
            RadiusDecisionKindContracts.Challenge => RadiusCode.AccessChallenge,
            _ => RadiusCode.AccessReject,
        };
        return RadiusPacketProtocol.Response(code, request, attributes, client.Secret);
    }
}
