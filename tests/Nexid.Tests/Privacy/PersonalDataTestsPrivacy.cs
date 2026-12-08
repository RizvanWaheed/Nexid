using Nexid.Auth;

namespace Nexid.Tests.Privacy;

/// <summary>
/// Data-subject requests (export, erasure) fan out to every service that holds personal data; biometric templates are
/// personal data of a special category, so every biometric service must be among them.
/// </summary>
public sealed class PersonalDataTestsPrivacy
{
    [Fact]
    public void Every_biometric_service_answers_data_subject_requests()
    {
        Assert.Contains(ServiceNames.Biometric, ServiceNames.PersonalDataHolders);
        Assert.All(ServiceNames.Biometrics, s => Assert.Contains(s, ServiceNames.PersonalDataHolders));
    }

    [Fact]
    public void Personal_data_holders_are_known_services_listed_once()
    {
        Assert.All(ServiceNames.PersonalDataHolders, s => Assert.Contains(s, ServiceNames.All));
        Assert.Equal(ServiceNames.PersonalDataHolders.Count, ServiceNames.PersonalDataHolders.Distinct().Count());
    }
}
