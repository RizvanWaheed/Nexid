namespace Nexid.Privacy.Application.Abstractions;

/// <summary>Address and browser recorded with a consent answer.</summary>
public interface IClientContextAbstractions
{
    string? IpAddress { get; }
    string? UserAgent { get; }
}
