using Nexid.Privacy.Domain;

namespace Nexid.Privacy.Application.Contracts;

public sealed record ConsentChoiceContracts(string Key, bool Granted);
