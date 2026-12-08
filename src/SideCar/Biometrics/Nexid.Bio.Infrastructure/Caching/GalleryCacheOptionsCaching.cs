namespace Nexid.Bio.Caching;

public sealed class GalleryCacheOptionsCaching
{
    public const string SectionName = "Nexid:Biometrics:Gallery";

    /// <summary>
    /// Upper bound on staleness. Local invalidation is immediate; the TTL covers enrolments
    /// performed by other replicas when the service is scaled out.
    /// </summary>
    public TimeSpan TimeToLive { get; set; } = TimeSpan.FromMinutes(5);
}
