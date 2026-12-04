namespace Nexid.Protocol.Radius.Domain;

public enum RadiusAttributeType : byte
{
    UserName = 1,
    UserPassword = 2,
    ChapPassword = 3,
    NasIpAddress = 4,
    FilterId = 11,
    ReplyMessage = 18,
    State = 24,
    Class = 25,
    SessionTimeout = 27,
    CallingStationId = 31,
    NasIdentifier = 32,
    EapMessage = 79,
    MessageAuthenticator = 80,
}
