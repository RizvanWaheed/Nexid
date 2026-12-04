namespace Nexid.Directory.Application.Features.Account;

public static class AccountDirectorySupportAccount
{
    public static string? Clean(string? value, int max)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        value = value.Trim();
        return value.Length > max ? value[..max] : value;
    }
}
