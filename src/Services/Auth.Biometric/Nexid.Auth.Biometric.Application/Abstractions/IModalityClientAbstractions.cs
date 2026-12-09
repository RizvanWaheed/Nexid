using System.Text.Json;
using Nexid.Auth.Biometric.Application.Contracts;

namespace Nexid.Auth.Biometric.Application.Abstractions;

/// <summary>Calls the biometric services (bio-subjects and bio-{modality}) with service tokens.</summary>
public interface IModalityClientAbstractions
{
    /// <summary>The services of these modalities that are deployed (<c>Nexid:Modules</c>).</summary>
    bool IsDeployed(string modality);

    Task<JsonElement?> GetCapabilitiesAsync(string modality, CancellationToken ct);
    Task EnsureUserSubjectAsync(Guid userId, CancellationToken ct);
    Task<ModalityResultContracts> EnrollAsync(string modality, Guid subjectId, CaptureUploadContracts capture, CancellationToken ct);
    Task<JsonElement?> ListTemplatesAsync(string modality, Guid subjectId, CancellationToken ct);
    Task<int> EraseAsync(string modality, Guid subjectId, CancellationToken ct);
}
