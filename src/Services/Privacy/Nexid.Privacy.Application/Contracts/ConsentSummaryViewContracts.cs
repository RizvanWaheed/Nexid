using Nexid.Privacy.Domain;

namespace Nexid.Privacy.Application.Contracts;

/// <param name="Granted">Users whose current answer to the current version is yes.</param>
public sealed record ConsentSummaryViewContracts(string Key, string Name, int Version, int Granted, int Withdrawn);
