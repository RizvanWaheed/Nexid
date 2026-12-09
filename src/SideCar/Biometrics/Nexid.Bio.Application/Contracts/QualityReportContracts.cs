namespace Nexid.Bio.Contracts;

public sealed record QualityReportContracts(
    double Score,
    double Brightness,
    double Contrast,
    double Sharpness,
    double ExposureClipping,
    int Width,
    int Height,
    IReadOnlyList<string> Issues);
