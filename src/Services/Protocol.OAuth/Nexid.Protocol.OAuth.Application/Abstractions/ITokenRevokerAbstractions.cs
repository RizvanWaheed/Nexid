namespace Nexid.Protocol.OAuth.Application.Abstractions;

/// <summary>Revokes every authorization and token issued to a subject (leavers, suspension, erasure).</summary>
public interface ITokenRevokerAbstractions
{
    Task<int> RevokeSubjectAsync(Guid userId, CancellationToken ct);
}
