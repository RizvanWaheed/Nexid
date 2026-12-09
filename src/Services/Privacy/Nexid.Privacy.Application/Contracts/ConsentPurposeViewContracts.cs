using Nexid.Privacy.Domain;

namespace Nexid.Privacy.Application.Contracts;

public sealed record ConsentPurposeViewContracts(Guid Id, string Key, string Name, string Description, ConsentLegalBasis LegalBasis, int Version, bool AskAtSignIn, bool Active,
    DateTimeOffset UpdatedAt);
