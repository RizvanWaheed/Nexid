using Nexid.Bio.Contracts;

namespace Nexid.Bio.Abstractions;

/// <summary>Decrypted, prepared templates of a tenant's active subjects, for 1:N search in this modality.</summary>
public interface IGalleryCacheAbstractions
{
    ValueTask<IReadOnlyList<GalleryEntryContracts>> GetAsync(Guid tenantId, CancellationToken ct);

    void Invalidate(Guid tenantId);
}
