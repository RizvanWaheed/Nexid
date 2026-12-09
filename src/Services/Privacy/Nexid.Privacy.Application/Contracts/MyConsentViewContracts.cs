using Nexid.Privacy.Domain;

namespace Nexid.Privacy.Application.Contracts;

/// <param name="Granted">The latest answer (null: never answered).</param>
/// <param name="UpToDate">The latest answer is for the current version of the purpose.</param>
public sealed record MyConsentViewContracts(ConsentPurposeViewContracts Purpose, bool? Granted, DateTimeOffset? RecordedAt, bool UpToDate);
