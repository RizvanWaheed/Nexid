namespace Nexid.Bio.Hosting;

/// <summary>Upload limits of capture requests.</summary>
public static class ApiLimitsHosting
{
    public const int MaxFiles = 32;
    public const long MaxFileBytes = 10L * 1024 * 1024;
    public const long MaxRequestBytes = MaxFiles * MaxFileBytes + 1024 * 1024;

    public static readonly IReadOnlySet<string> AllowedContentTypes =
        new HashSet<string>(["image/jpeg", "image/png", "image/bmp", "image/webp", "image/x-ms-bmp"], StringComparer.OrdinalIgnoreCase);
}
