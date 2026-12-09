using Nexid.Privacy.Domain;

namespace Nexid.Privacy.Application.Contracts;

public sealed record ConsentRecordViewContracts(string PurposeKey, int PurposeVersion, bool Granted, string Source, DateTimeOffset RecordedAt, string? IpAddress);
