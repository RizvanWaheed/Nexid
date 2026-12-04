namespace Nexid.Protocol.Radius.Application.Contracts;

public sealed record RadiusDecisionContracts(RadiusDecisionKindContracts Kind, string? ReplyMessage = null, byte[]? State = null, IReadOnlyList<string>? FilterIds = null,
    string? Class = null)
{
    public static RadiusDecisionContracts Reject(string? message = null) => new(RadiusDecisionKindContracts.Reject, message);
}
