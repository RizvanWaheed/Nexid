using Microsoft.AspNetCore.Http;
using Nexid.Auth.Biometric.Application.Contracts;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Biometric.Api;

/// <summary>Reads a capture from a multipart request: <c>images</c> (1–32 files), optional <c>position</c> and <c>source</c>, plus named text fields.</summary>
public static class BiometricFormReader
{
    public const int MaxFiles = 32;
    public const long MaxFileBytes = 10L * 1024 * 1024;
    public const long MaxRequestBytes = MaxFiles * MaxFileBytes + 1024 * 1024;

    private static readonly HashSet<string> Types = new(["image/jpeg", "image/png", "image/bmp", "image/webp", "image/x-ms-bmp"], StringComparer.OrdinalIgnoreCase);

    public static async Task<(CaptureUploadContracts Capture, IFormCollection Form)> ReadAsync(HttpRequest request, CancellationToken ct)
    {
        if (!request.HasFormContentType) throw new DomainValidationExceptionDomain("Send the capture as multipart/form-data.");
        var form = await request.ReadFormAsync(ct);
        var files = form.Files.GetFiles("images");
        if (files.Count is 0 or > MaxFiles) throw new DomainValidationExceptionDomain($"Send 1 to {MaxFiles} images in the 'images' field.");
        var captured = new List<CaptureFileContracts>(files.Count);
        foreach (var file in files)
        {
            if (file.Length is 0 or > MaxFileBytes) throw new DomainValidationExceptionDomain("Each image must be between 1 byte and 10 MB.");
            if (!Types.Contains(file.ContentType)) throw new DomainValidationExceptionDomain("Use JPEG, PNG, BMP or WebP images.");
            var data = new byte[file.Length];
            await using var stream = file.OpenReadStream();
            await stream.ReadExactlyAsync(data, ct);
            captured.Add(new CaptureFileContracts(Path.GetFileName(file.FileName), file.ContentType, data));
        }
        string? Field(string name) => form[name].ToString() is { Length: > 0 and <= 64 } v ? v : null;
        return (new CaptureUploadContracts(captured, Field("position"), Field("source")), form);
    }
}
