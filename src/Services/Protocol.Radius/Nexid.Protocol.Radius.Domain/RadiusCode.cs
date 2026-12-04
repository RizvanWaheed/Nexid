namespace Nexid.Protocol.Radius.Domain;

/// <summary>RFC 2865 §3 / RFC 5997 packet codes.</summary>
public enum RadiusCode : byte
{
    AccessRequest = 1,
    AccessAccept = 2,
    AccessReject = 3,
    AccountingRequest = 4,
    AccountingResponse = 5,
    AccessChallenge = 11,
    StatusServer = 12,
}
