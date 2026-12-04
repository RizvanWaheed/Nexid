namespace Nexid.Protocol.Radius.Application.Contracts;

public sealed record RadiusServerInfoContracts(string Host, int AuthenticationPort, IReadOnlyList<string> SupportedMethods, IReadOnlyList<RadiusClientViewContracts> Clients);
