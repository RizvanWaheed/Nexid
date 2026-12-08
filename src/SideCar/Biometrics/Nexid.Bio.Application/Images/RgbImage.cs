namespace Nexid.Bio.Images;

/// <summary>
/// Minimal 8-bit RGB raster (interleaved, row-major). Library-independent so engines and
/// tests do not depend on a specific imaging package.
/// </summary>
public sealed class RgbImage
{
    public RgbImage(int width, int height, byte[] pixels)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        ArgumentNullException.ThrowIfNull(pixels);

        if (pixels.Length != checked(width * height * 3))
        {
            throw new ArgumentException("Pixel buffer length must equal width * height * 3.", nameof(pixels));
        }

        Width = width;
        Height = height;
        Pixels = pixels;
    }

    public int Width { get; }

    public int Height { get; }

    public byte[] Pixels { get; }

    /// <summary>ITU-R BT.601 luma.</summary>
    public byte[] ToGrayscale()
    {
        var gray = new byte[Width * Height];
        var src = Pixels;
        for (int i = 0, p = 0; i < gray.Length; i++, p += 3)
        {
            gray[i] = (byte)(((src[p] * 299) + (src[p + 1] * 587) + (src[p + 2] * 114) + 500) / 1000);
        }

        return gray;
    }

    /// <summary>Crops a region; areas outside the image are filled with black.</summary>
    public RgbImage Crop(int x, int y, int width, int height)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);

        var dst = new byte[width * height * 3];
        var x0 = Math.Max(0, x);
        var x1 = Math.Min(Width, x + width);
        if (x1 > x0)
        {
            for (var row = 0; row < height; row++)
            {
                var sy = y + row;
                if ((uint)sy >= (uint)Height)
                {
                    continue;
                }

                Buffer.BlockCopy(Pixels, ((sy * Width) + x0) * 3, dst, ((row * width) + (x0 - x)) * 3, (x1 - x0) * 3);
            }
        }

        return new RgbImage(width, height, dst);
    }

    /// <summary>Resizes with area averaging for large reductions, then bilinear interpolation.</summary>
    public RgbImage Resize(int width, int height)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);

        if (width == Width && height == Height)
        {
            return new RgbImage(width, height, (byte[])Pixels.Clone());
        }

        var factor = Math.Min(Width / width, Height / height);
        var source = factor >= 2 ? BoxDownsample(factor) : this;
        return source.ResizeBilinear(width, height);
    }

    public RgbImage RotateClockwise(int quarterTurns)
    {
        var turns = ((quarterTurns % 4) + 4) % 4;
        if (turns == 0)
        {
            return this;
        }

        var newWidth = turns == 2 ? Width : Height;
        var newHeight = turns == 2 ? Height : Width;
        var dst = new byte[Pixels.Length];

        for (var y = 0; y < Height; y++)
        {
            for (var x = 0; x < Width; x++)
            {
                var (dx, dy) = turns switch
                {
                    1 => (Height - 1 - y, x),
                    2 => (Width - 1 - x, Height - 1 - y),
                    _ => (y, Width - 1 - x)
                };

                var s = ((y * Width) + x) * 3;
                var d = ((dy * newWidth) + dx) * 3;
                dst[d] = Pixels[s];
                dst[d + 1] = Pixels[s + 1];
                dst[d + 2] = Pixels[s + 2];
            }
        }

        return new RgbImage(newWidth, newHeight, dst);
    }

    /// <summary>Bilinear sample at sub-pixel coordinates; outside the image yields black.</summary>
    public void SampleBilinear(double x, double y, Span<byte> rgb)
    {
        if (x < 0 || y < 0 || x > Width - 1 || y > Height - 1)
        {
            rgb[..3].Clear();
            return;
        }

        var x0 = (int)x;
        var y0 = (int)y;
        var x1 = Math.Min(x0 + 1, Width - 1);
        var y1 = Math.Min(y0 + 1, Height - 1);
        var wx = x - x0;
        var wy = y - y0;

        var p00 = ((y0 * Width) + x0) * 3;
        var p10 = ((y0 * Width) + x1) * 3;
        var p01 = ((y1 * Width) + x0) * 3;
        var p11 = ((y1 * Width) + x1) * 3;

        for (var c = 0; c < 3; c++)
        {
            var top = (Pixels[p00 + c] * (1 - wx)) + (Pixels[p10 + c] * wx);
            var bottom = (Pixels[p01 + c] * (1 - wx)) + (Pixels[p11 + c] * wx);
            rgb[c] = ClampToByte((top * (1 - wy)) + (bottom * wy));
        }
    }

    private RgbImage ResizeBilinear(int width, int height)
    {
        var dst = new byte[width * height * 3];
        var scaleX = (double)Width / width;
        var scaleY = (double)Height / height;
        Span<byte> pixel = stackalloc byte[3];

        for (var y = 0; y < height; y++)
        {
            var fy = Math.Clamp(((y + 0.5) * scaleY) - 0.5, 0, Height - 1);
            for (var x = 0; x < width; x++)
            {
                var fx = Math.Clamp(((x + 0.5) * scaleX) - 0.5, 0, Width - 1);
                SampleBilinear(fx, fy, pixel);
                var d = ((y * width) + x) * 3;
                dst[d] = pixel[0];
                dst[d + 1] = pixel[1];
                dst[d + 2] = pixel[2];
            }
        }

        return new RgbImage(width, height, dst);
    }

    private RgbImage BoxDownsample(int factor)
    {
        var width = Math.Max(1, Width / factor);
        var height = Math.Max(1, Height / factor);
        var dst = new byte[width * height * 3];
        var area = factor * factor;

        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                int r = 0, g = 0, b = 0;
                for (var dy = 0; dy < factor; dy++)
                {
                    var row = ((((y * factor) + dy) * Width) + (x * factor)) * 3;
                    for (var dx = 0; dx < factor; dx++)
                    {
                        var p = row + (dx * 3);
                        r += Pixels[p];
                        g += Pixels[p + 1];
                        b += Pixels[p + 2];
                    }
                }

                var d = ((y * width) + x) * 3;
                dst[d] = (byte)(r / area);
                dst[d + 1] = (byte)(g / area);
                dst[d + 2] = (byte)(b / area);
            }
        }

        return new RgbImage(width, height, dst);
    }

    private static byte ClampToByte(double value) => (byte)Math.Clamp((int)(value + 0.5), 0, 255);
}
