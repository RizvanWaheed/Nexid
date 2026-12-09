using Nexid.Auth.Otp.Application.Services;

namespace Nexid.Tests.Otp;

/// <summary>Codes, hashes, masked destinations, phone numbers and return URLs of the otp service.</summary>
public sealed class OtpCodeTestsOtp
{
    [Theory]
    [InlineData(6, 6)]
    [InlineData(8, 8)]
    [InlineData(2, 6)]   // never shorter than 6 digits
    [InlineData(40, 10)] // nor longer than 10
    public void Codes_are_digits_of_the_configured_length(int requested, int expected)
    {
        var code = OtpCodeServices.NewCode(requested);
        Assert.Equal(expected, code.Length);
        Assert.All(code, c => Assert.True(char.IsAsciiDigit(c)));
    }

    [Fact]
    public void Codes_are_hashed_per_challenge_and_normalised()
    {
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        Assert.Equal(OtpCodeServices.HashCode(a, "123456"), OtpCodeServices.HashCode(a, "123 456"));
        Assert.Equal(OtpCodeServices.HashCode(a, "123456"), OtpCodeServices.HashCode(a, "123-456"));
        Assert.NotEqual(OtpCodeServices.HashCode(a, "123456"), OtpCodeServices.HashCode(b, "123456"));
        Assert.True(OtpCodeServices.Same(OtpCodeServices.HashCode(a, "000111"), OtpCodeServices.HashCode(a, "000111")));
        Assert.False(OtpCodeServices.Same(OtpCodeServices.HashCode(a, "000111"), OtpCodeServices.HashCode(a, "000112")));
        Assert.False(OtpCodeServices.Same(null, OtpCodeServices.HashCode(a, "000111")));
    }

    [Fact]
    public void Tokens_and_activation_codes_are_random_and_unambiguous()
    {
        Assert.NotEqual(OtpCodeServices.NewToken(), OtpCodeServices.NewToken());
        Assert.True(OtpCodeServices.NewToken().Length >= 43);
        var code = OtpCodeServices.NewActivationCode();
        Assert.Equal(10, code.Length);
        Assert.DoesNotContain(code, c => c is '0' or 'O' or '1' or 'I' or 'L');
    }

    [Theory]
    [InlineData("alice@example.com", "a•••e@example.com")]
    [InlineData("al@example.com", "a•••@example.com")]
    [InlineData("a@example.com", "a•••@example.com")]
    [InlineData("nope", "•••")]
    public void Email_addresses_are_masked(string email, string expected) =>
        Assert.Equal(expected, OtpCodeServices.MaskEmail(email));

    [Theory]
    [InlineData("+923001234567", "+92••••••4567")]
    [InlineData("+14155550100", "+14•••••0100")]
    [InlineData("+1234", "•••")]
    public void Phone_numbers_are_masked(string e164, string expected) =>
        Assert.Equal(expected, OtpCodeServices.MaskPhone(e164));

    [Theory]
    [InlineData("+92 (300) 123-4567", "+923001234567")]
    [InlineData("0092 300 1234567", "+923001234567")]
    [InlineData("+44 20 7946 0958", "+442079460958")]
    [InlineData("03001234567", null)]        // national format: no country code
    [InlineData("+0 300 1234567", null)]     // country codes never start with 0
    [InlineData("+92 300 123x4567", null)]
    [InlineData("+1234567", null)]           // too short
    [InlineData("+1234567890123456", null)]  // too long
    [InlineData("", null)]
    public void Phone_numbers_are_normalised_to_e164(string input, string? expected) =>
        Assert.Equal(expected, PhoneNumberServices.Normalize(input));

    [Theory]
    [InlineData(new string[0], "+923001234567", true)]
    [InlineData(new[] { "92" }, "+923001234567", true)]
    [InlineData(new[] { "+44", "1" }, "+923001234567", false)]
    [InlineData(new[] { " +92 " }, "+923001234567", true)]
    public void Sms_country_allow_list(string[] codes, string e164, bool allowed) =>
        Assert.Equal(allowed, PhoneNumberServices.Allowed(codes, e164));

    [Theory]
    [InlineData("/account", "/account")]
    [InlineData("/connect/authorize?client_id=x", "/connect/authorize?client_id=x")]
    [InlineData("//evil.com", null)]
    [InlineData("/\\evil.com", null)]
    [InlineData("https://evil.com", null)]
    [InlineData("/a\\b", null)]
    [InlineData(null, null)]
    public void Magic_links_only_continue_to_local_paths(string? input, string? expected) =>
        Assert.Equal(expected, ReturnUrlServices.Sanitize(input));
}
