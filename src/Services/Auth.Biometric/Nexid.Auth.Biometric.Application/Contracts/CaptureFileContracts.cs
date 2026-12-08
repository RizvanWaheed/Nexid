namespace Nexid.Auth.Biometric.Application.Contracts;

/// <summary>One uploaded image of a capture, relayed as-is to the modality service.</summary>
public sealed record CaptureFileContracts(string FileName, string ContentType, byte[] Data);
