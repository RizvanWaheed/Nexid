using Nexid.Bio.Contracts;
using Nexid.Bio.Domain;
using Nexid.Bio.Images;

namespace Nexid.Bio.Abstractions;

public interface IQualityAssessorAbstractions
{
    QualityReportContracts Assess(BiometricModalityDomain modality, RgbImage image);
}
