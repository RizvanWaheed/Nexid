using Nexid.Directory.Application.Contracts;
using Nexid.Directory.Domain;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Directory.Application.Features.Admin;

public static class AdminGroupSupportAdmin
{
    public static void Validate(GroupInputContracts input)
    {
        if (string.IsNullOrWhiteSpace(input.Name) || input.Name.Length > 256) throw new DomainValidationExceptionDomain("Group name is required (max 256 characters).");
    }
}
