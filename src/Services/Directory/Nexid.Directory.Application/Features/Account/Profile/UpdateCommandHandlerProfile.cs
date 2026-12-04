using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Auditing;
using Nexid.Common.Cqrs;
using Nexid.Auth.Security;
using Nexid.Directory.Application.Abstractions;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;
using static Nexid.Directory.Application.Features.Account.AccountDirectorySupportAccount;

namespace Nexid.Directory.Application.Features.Account.Profile;

/// <summary>Handles <see cref="UpdateCommandProfile"/> (PUT <c>/api/account/me</c>: Update my profile).</summary>
public sealed class UpdateCommandHandlerProfile(ICurrentUserSecurity user, IDirectoryDbContextAbstractions db, IAuditPublisherAuditing audit) : ICommandHandlerCqrs<UpdateCommandProfile, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(UpdateCommandProfile command, CancellationToken ct)
    {
        var input = command.Input;
        var u = await db.Users.FirstOrDefaultAsync(x => x.Id == user.UserId, ct) ?? throw new NotFoundExceptionDomain("User");
        var locale = Clean(input.Locale, 16);
        if (locale is not null)
            locale = LocalesDomain.Normalize(locale) ?? throw new DomainValidationExceptionDomain($"Unsupported language '{input.Locale}'.");
        if (u.Source == IdentitySourceDomain.Ldap)
        {
            // Attributes are owned by the corporate directory; the display language is a personal preference and stays editable.
            if (Clean(input.DisplayName, 256) != u.DisplayName || Clean(input.GivenName, 128) != u.GivenName
                || Clean(input.FamilyName, 128) != u.FamilyName || Clean(input.PhoneNumber, 32) != u.PhoneNumber)
                return OutcomeCqrs.Problem(409, "directory_managed", "Your profile is managed by the corporate directory.");
            u.Locale = locale;
        }
        else
        {
            u.DisplayName = Clean(input.DisplayName, 256);
            u.GivenName = Clean(input.GivenName, 128);
            u.FamilyName = Clean(input.FamilyName, 128);
            u.Locale = locale;
            u.PhoneNumber = Clean(input.PhoneNumber, 32);
        }
        audit.Enqueue(new AuditEntryAuditing("user.profile.updated") { TargetType = "user", TargetId = u.Id.ToString() });
        await db.SaveChangesAsync(ct);
        return OutcomeCqrs.NoContent();
    }
}
