using Nexid.Bio.Domain;
using Nexid.Bio.Subjects.Domain;
using Nexid.Common.SharedKernel;

namespace Nexid.Bio.Tests.Subjects;

public sealed class BiometricSubjectTestsSubjects
{
    [Fact]
    public void A_status_change_reports_whether_anything_changed()
    {
        var now = DateTimeOffset.UtcNow;
        var subject = BiometricSubject.Create(Guid.NewGuid(), " 35202-0000000-0 ", "Test", null, now);
        Assert.Equal("35202-0000000-0", subject.ExternalId);
        Assert.False(subject.ChangeStatus(BiometricSubjectStatusDomain.Active, now));
        Assert.True(subject.ChangeStatus(BiometricSubjectStatusDomain.Suspended, now.AddMinutes(1)));
        Assert.Equal(BiometricSubjectStatusDomain.Suspended, subject.Status);
    }

    [Fact]
    public void An_external_id_is_required() =>
        Assert.Throws<DomainValidationExceptionDomain>(() => BiometricSubject.Create(Guid.NewGuid(), "  ", null, null, DateTimeOffset.UtcNow));

    [Fact]
    public void A_users_subject_has_the_users_id()
    {
        var user = Guid.NewGuid();
        var subject = BiometricSubject.ForUser(user, "Ada", DateTimeOffset.UtcNow);
        Assert.Equal(user, subject.Id);
        Assert.Equal(user, subject.UserId);
        Assert.Equal($"user:{user:D}", subject.ExternalId);
        Assert.Throws<DomainValidationExceptionDomain>(() => BiometricSubject.Create(Guid.NewGuid(), "x", null, user, DateTimeOffset.UtcNow));
    }
}
