using Microsoft.Extensions.Options;
using Nexid.Bio.Abstractions;
using Nexid.Bio.Domain;
using Nexid.Bio.Images;
using SkiaSharp;

namespace Nexid.Bio.Imaging;

/// <summary>Decodes JPEG/PNG/BMP/WebP via SkiaSharp (MIT), honouring EXIF rotation.</summary>
internal sealed class SkiaImageDecoderImaging(IOptions<ImagingOptionsImaging> options) : IImageDecoderAbstractions
{
    public RgbImage Decode(ReadOnlyMemory<byte> encoded)
    {
        if (encoded.IsEmpty)
        {
            throw new BiometricCaptureExceptionDomain(ReasonCodesDomain.ImageInvalid, "Image payload is empty.");
        }

        var limits = options.Value;
        using var data = SKData.CreateCopy(encoded.ToArray());
        using var codec = SKCodec.Create(data)
            ?? throw new BiometricCaptureExceptionDomain(ReasonCodesDomain.ImageInvalid, "Unsupported or corrupt image. Use JPEG, PNG, BMP or WebP.");

        var info = codec.Info;
        if (info.Width <= 0 || info.Height <= 0 || (long)info.Width * info.Height > limits.MaxPixels)
        {
            throw new BiometricCaptureExceptionDomain(ReasonCodesDomain.ImageTooLarge, $"Image dimensions {info.Width}x{info.Height} exceed the allowed pixel budget.");
        }

        var target = new SKImageInfo(info.Width, info.Height, SKColorType.Rgba8888, SKAlphaType.Unpremul);
        using var bitmap = new SKBitmap(target);
        var result = codec.GetPixels(target, bitmap.GetPixels());
        if (result is not (SKCodecResult.Success or SKCodecResult.IncompleteInput))
        {
            throw new BiometricCaptureExceptionDomain(ReasonCodesDomain.ImageInvalid, $"Image decoding failed ({result}).");
        }

        var width = info.Width;
        var height = info.Height;
        var rowBytes = bitmap.RowBytes;
        var source = bitmap.GetPixelSpan();
        var rgb = new byte[width * height * 3];

        for (var y = 0; y < height; y++)
        {
            var row = source.Slice(y * rowBytes, width * 4);
            var o = y * width * 3;
            for (var x = 0; x < width; x++)
            {
                var p = x * 4;
                rgb[o++] = row[p];
                rgb[o++] = row[p + 1];
                rgb[o++] = row[p + 2];
            }
        }

        var image = new RgbImage(width, height, rgb);
        image = codec.EncodedOrigin switch
        {
            SKEncodedOrigin.RightTop => image.RotateClockwise(1),
            SKEncodedOrigin.BottomRight => image.RotateClockwise(2),
            SKEncodedOrigin.LeftBottom => image.RotateClockwise(3),
            _ => image
        };

        var longest = Math.Max(image.Width, image.Height);
        if (longest > limits.MaxDimension)
        {
            var scale = (double)limits.MaxDimension / longest;
            image = image.Resize(
                Math.Max(1, (int)Math.Round(image.Width * scale)),
                Math.Max(1, (int)Math.Round(image.Height * scale)));
        }

        return image;
    }
}
