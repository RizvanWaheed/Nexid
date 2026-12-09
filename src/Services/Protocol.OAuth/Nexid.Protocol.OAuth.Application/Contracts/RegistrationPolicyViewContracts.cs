namespace Nexid.Protocol.OAuth.Application.Contracts;

/// <summary>
/// The rules, plus what the installation allows (<c>Nexid:OAuth:Registration</c>) and the endpoints clients use: an
/// organisation cannot turn on what the installation has turned off.
/// </summary>
public sealed record RegistrationPolicyViewContracts(string Mode, bool ClientMetadataDocuments, IReadOnlyList<string> TrustedClientDomains, int UnusedClientDays,
    bool InstallationEnabled, bool InstallationMetadataDocuments, bool IsDefaultTenant, string RegistrationEndpoint);
