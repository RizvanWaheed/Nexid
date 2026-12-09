namespace Nexid.Auth.Biometric.Application.Contracts;

/// <summary>A capture from the browser or a device: images plus optional position (finger, eye…) and source.</summary>
public sealed record CaptureUploadContracts(IReadOnlyList<CaptureFileContracts> Files, string? Position, string? Source);
