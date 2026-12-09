using Microsoft.AspNetCore.Http;
using Nexid.Bio.Contracts;
using Nexid.Bio.Domain;
using Nexid.Bio.Services;

namespace Nexid.Bio.Hosting;

/// <summary>
/// Reads a multipart capture: <c>images</c> (one or more files), <c>position</c>, <c>source</c> and an optional <c>modality</c>
/// that must match the service. Extra fields (e.g. <c>maxCandidates</c>) are returned in <see cref="Fields"/>.
/// </summary>
public sealed record CaptureFormHosting(CaptureInputContracts Capture, IFormCollection Fields)
{
    public static async Task<CaptureFormHosting> ReadAsync(HttpRequest request, CurrentModalityService service, CancellationToken ct)
    {
        if (!request.HasFormContentType)
            throw new BiometricRequestExceptionDomain("request.multipart_required", "Content-Type must be multipart/form-data.");
        var form = await request.ReadFormAsync(ct);
        var modality = ParseEnum<BiometricModalityDomain>(form, "modality") ?? service.Modality;
        if (modality != service.Modality)
            throw new BiometricRequestExceptionDomain(ReasonCodesDomain.ModalityMismatch, $"This endpoint accepts {service.Modality} captures only.");
        var position = ParseEnum<BiometricPositionDomain>(form, "position") ?? BiometricPositionDomain.Unspecified;
        var source = ParseEnum<CaptureSourceDomain>(form, "source") ?? CaptureSourceDomain.Upload;

        var files = form.Files.GetFiles("images");
        if (files.Count == 0) throw new BiometricRequestExceptionDomain("request.images_required", "At least one file in field 'images' is required.");
        if (files.Count > ApiLimitsHosting.MaxFiles)
            throw new BiometricRequestExceptionDomain("request.too_many_images", $"At most {ApiLimitsHosting.MaxFiles} images are accepted per request.");
        var images = new List<ReadOnlyMemory<byte>>(files.Count);
        foreach (var file in files)
        {
            if (file.Length is 0 or > ApiLimitsHosting.MaxFileBytes)
                throw new BiometricRequestExceptionDomain("request.image_size_invalid", $"Each image must be between 1 byte and {ApiLimitsHosting.MaxFileBytes / (1024 * 1024)} MB.");
            if (!ApiLimitsHosting.AllowedContentTypes.Contains(file.ContentType))
                throw new BiometricRequestExceptionDomain("request.image_type_invalid", $"Unsupported image type '{file.ContentType}'. Use JPEG, PNG, BMP or WebP.");
            var buffer = new byte[file.Length];
            await using var stream = file.OpenReadStream();
            await stream.ReadExactlyAsync(buffer, ct);
            images.Add(buffer);
        }
        return new CaptureFormHosting(new CaptureInputContracts(modality, position, source, images), form);
    }

    public int? Int(string key) => int.TryParse(Fields[key].ToString(), out var value) ? value : null;

    private static T? ParseEnum<T>(IFormCollection form, string key) where T : struct, Enum
    {
        var raw = form[key].ToString();
        if (string.IsNullOrWhiteSpace(raw)) return null;
        if (!Enum.TryParse<T>(raw, ignoreCase: true, out var value) || !Enum.IsDefined(value) || int.TryParse(raw, out _))
            throw new BiometricRequestExceptionDomain("request.field_invalid", $"'{raw}' is not a valid {key}. Allowed: {string.Join(", ", Enum.GetNames<T>())}.");
        return value;
    }
}
