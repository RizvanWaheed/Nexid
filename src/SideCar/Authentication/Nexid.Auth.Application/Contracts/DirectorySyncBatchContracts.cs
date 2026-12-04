namespace Nexid.Auth.Contracts;

/// <summary>
/// Pushed by the LDAP service. <see cref="FullSync"/> means the batch contains every identity of the connector,
/// allowing leavers to be detected when <see cref="DeprovisionMissing"/> is set.
/// </summary>
public sealed record DirectorySyncBatchContracts(
    Guid ConnectorId,
    string ConnectorName,
    IReadOnlyList<DirectorySyncRecordContracts> Records,
    bool FullSync,
    bool DeprovisionMissing,
    bool SyncGroups,
    bool AllowCreate);
