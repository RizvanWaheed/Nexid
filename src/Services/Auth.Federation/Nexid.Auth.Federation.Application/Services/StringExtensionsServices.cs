namespace Nexid.Auth.Federation.Application.Services;

public static class StringExtensionsServices
{
    public static string? NullIfEmpty(this string? s) => string.IsNullOrWhiteSpace(s) ? null : s;
}
