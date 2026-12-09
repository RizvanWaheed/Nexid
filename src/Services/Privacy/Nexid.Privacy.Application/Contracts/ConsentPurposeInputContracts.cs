using Nexid.Privacy.Domain;

namespace Nexid.Privacy.Application.Contracts;

/// <param name="RequireNewConsent">On update: raise the version so that earlier answers no longer count.</param>
public sealed record ConsentPurposeInputContracts(string Key, string Name, string Description, ConsentLegalBasis LegalBasis, bool AskAtSignIn, bool RequireNewConsent = false);
