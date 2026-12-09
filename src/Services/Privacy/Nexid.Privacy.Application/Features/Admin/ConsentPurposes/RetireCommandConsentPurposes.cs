using Nexid.Common.Cqrs;
using Nexid.Privacy.Application.Contracts;

namespace Nexid.Privacy.Application.Features.Admin.ConsentPurposes;

/// <summary>DELETE <c>/api/admin/privacy/purposes/{id:guid}</c>: Retire a purpose (its consent records are kept).</summary>
public sealed record RetireCommandConsentPurposes(Guid Id) : ICommandCqrs<OutcomeCqrs>;
