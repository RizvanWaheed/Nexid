using System.Text.RegularExpressions;

namespace Nexid.Tenant.Application.Features.Admin;

public static partial class AdminTenantSupportAdmin
{
    [GeneratedRegex("^#[0-9a-fA-F]{6}$")]
    public static partial Regex HexColor();
}
