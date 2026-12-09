namespace Nexid.Bio.Imaging;

public sealed class ImagingOptionsImaging
{
    public const string SectionName = "Nexid:Biometrics:Imaging";

    /// <summary>Images whose longest side exceeds this are downscaled after decoding.</summary>
    public int MaxDimension { get; set; } = 2048;

    /// <summary>Decoded-pixel guard against decompression bombs.</summary>
    public long MaxPixels { get; set; } = 40_000_000;
}
