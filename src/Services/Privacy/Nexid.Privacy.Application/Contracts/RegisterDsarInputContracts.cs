using Nexid.Auth.SharedKernel;

namespace Nexid.Privacy.Application.Contracts;

public sealed record RegisterDsarInputContracts(string SubjectEmail, DsarTypeDomain Type, string? Details);
