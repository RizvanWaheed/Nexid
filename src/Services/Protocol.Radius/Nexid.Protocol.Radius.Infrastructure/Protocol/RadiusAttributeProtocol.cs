using Nexid.Protocol.Radius.Domain;

namespace Nexid.Protocol.Radius.Infrastructure.Protocol;

public sealed record RadiusAttributeProtocol(RadiusAttributeType Type, byte[] Value);
