namespace Nexid.Protocol.OAuth.Application.Abstractions;

/// <summary>Validates an ID token Nexid issued (signature and issuer; it may have expired) and returns its subject when issued to the client.</summary>
public interface IIdTokenHintValidatorAbstractions
{
    Task<string?> SubjectAsync(string idToken, string clientId, CancellationToken ct);
}
