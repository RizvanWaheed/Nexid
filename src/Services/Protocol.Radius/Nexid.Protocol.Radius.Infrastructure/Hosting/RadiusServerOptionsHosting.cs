namespace Nexid.Protocol.Radius.Infrastructure.Hosting;

public sealed class RadiusServerOptionsHosting
{
    public const string Section = "Nexid:Radius";

    public int Port { get; set; } = 1812;
    public string PublicHost { get; set; } = "localhost";
    public int PublicPort { get; set; } = 1812;
    /// <summary>Concurrent Access-Requests being processed; excess datagrams are dropped (the NAS retransmits).</summary>
    public int MaxConcurrency { get; set; } = 256;
}
