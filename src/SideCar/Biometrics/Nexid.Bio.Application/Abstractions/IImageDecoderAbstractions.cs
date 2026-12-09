using Nexid.Bio.Domain;
using Nexid.Bio.Images;

namespace Nexid.Bio.Abstractions;

public interface IImageDecoderAbstractions
{
    /// <exception cref="BiometricCaptureExceptionDomain">Corrupt, unsupported or oversized image.</exception>
    RgbImage Decode(ReadOnlyMemory<byte> encoded);
}
