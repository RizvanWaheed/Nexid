using System.Text.Json;
using Nexid.Auth.Biometric.Application.Contracts;
using Nexid.Auth.Biometric.Application.Services;
using Nexid.Auth.Biometric.Domain;
using Nexid.Common.SharedKernel;

namespace Nexid.Tests.Biometric;

/// <summary>Biometric sign-in: the tenant policy, the amr values and the relay result parsing.</summary>
public sealed class BiometricLoginPolicyTestsBiometric
{
    private static readonly HashSet<string> Known = LoginPolicyService.KnownModalities.ToHashSet(StringComparer.Ordinal);

    [Fact]
    public void Default_policy_is_off_and_valid()
    {
        var policy = BiometricLoginPolicy.Default(Guid.NewGuid());
        Assert.False(policy.Enabled);
        Assert.False(policy.AllowIdentify);
        policy.Validate(Known);
        Assert.False(policy.Allows("face"));
    }

    [Fact]
    public void Modalities_are_normalised_and_checked()
    {
        var policy = new BiometricLoginPolicy { Enabled = true, Modalities = [" Face ", "face", "IRIS"], IdentifyModalities = ["face"] };
        policy.Validate(Known);
        Assert.Equal(new[] { "face", "iris" }, policy.Modalities);
        Assert.True(policy.Allows("iris"));
        Assert.Throws<DomainValidationExceptionDomain>(() => new BiometricLoginPolicy { Modalities = ["voice"] }.Validate(Known));
    }

    [Fact]
    public void Identify_modalities_must_be_enabled_and_the_margin_bounded()
    {
        Assert.Throws<DomainValidationExceptionDomain>(() =>
            new BiometricLoginPolicy { Enabled = true, Modalities = ["fingerprint"], IdentifyModalities = ["face"] }.Validate(Known));
        Assert.Throws<DomainValidationExceptionDomain>(() =>
            new BiometricLoginPolicy { Enabled = true, Modalities = ["face"], IdentifyMargin = 0.9 }.Validate(Known));
        Assert.Throws<DomainValidationExceptionDomain>(() =>
            new BiometricLoginPolicy { Enabled = true, Modalities = ["face"], AllowPrimary = false, AllowMfa = false, AllowIdentify = false }.Validate(Known));
    }

    [Theory]
    [InlineData("face", new[] { "bio", "face" })]
    [InlineData("fingerprint", new[] { "bio", "fpt" })]
    [InlineData("iris", new[] { "bio", "iris" })]
    [InlineData("retina", new[] { "bio", "retina" })]
    [InlineData("palm-vein", new[] { "bio" })]
    public void Amr_follows_RFC_8176(string modality, string[] amr) => Assert.Equal(amr, LoginPolicyService.AmrOf(modality));

    [Fact]
    public void Every_modality_service_is_known() =>
        Assert.Equal(new[] { "face", "fingerprint", "iris", "palm-print", "retina", "finger-vein", "palm-vein", "hand-geometry", "ear", "gait" }, LoginPolicyService.KnownModalities);

    [Fact]
    public void Relay_results_are_read_from_the_modality_json()
    {
        var subject = Guid.NewGuid();
        var user = Guid.NewGuid();
        using var doc = JsonDocument.Parse($$"""
            {"decision":"Match","score":0.71,"liveness":0.93,"candidates":[
              {"subjectId":"{{subject}}","userId":"{{user}}","score":0.71},
              {"subjectId":"{{Guid.NewGuid()}}","userId":null,"score":0.55}]}
            """);
        var result = new ModalityResultContracts(200, doc.RootElement.Clone());
        Assert.True(result.IsMatch);
        Assert.Equal(0.93, result.Liveness);
        Assert.Equal(2, result.Candidates.Count);
        Assert.Equal((subject, (Guid?)user, 0.71), result.Candidates[0]);
        Assert.Null(result.Candidates[1].UserId);

        using var problem = JsonDocument.Parse("""{"title":"No face found.","code":"capture.no_face"}""");
        var rejected = new ModalityResultContracts(422, problem.RootElement.Clone());
        Assert.False(rejected.IsMatch);
        Assert.Equal("capture.no_face", rejected.ReasonCode);
        Assert.Equal("No face found.", rejected.Reason);
    }

    [Fact]
    public void A_factor_is_listed_to_the_session_service_by_modality() =>
        Assert.Equal("biometric:hand-geometry", BiometricFactor.MethodOf("hand-geometry"));
}
