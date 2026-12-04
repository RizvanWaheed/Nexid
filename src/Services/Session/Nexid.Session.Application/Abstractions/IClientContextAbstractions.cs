namespace Nexid.Session.Application.Abstractions;

/// <summary>Port for facts about the calling client (IP address, user agent) used for session metadata.</summary>
public interface IClientContextAbstractions
{
    string? IpAddress { get; }
    string? UserAgent { get; }
}
