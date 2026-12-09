namespace Nexid.Privacy.Domain;

/// <summary>Lawful basis of a processing purpose (GDPR art. 6(1), LGPD art. 7). Only <see cref="Consent"/> is asked for and can be withdrawn.</summary>
public enum ConsentLegalBasis
{
    Consent = 0,
    Contract = 1,
    LegalObligation = 2,
    VitalInterests = 3,
    PublicTask = 4,
    LegitimateInterests = 5,
}
