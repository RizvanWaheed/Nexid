using Nexid.Common.Cqrs;
using Nexid.Privacy.Application.Contracts;

namespace Nexid.Privacy.Application.Features.Admin.ConsentPurposes;

/// <summary>PUT <c>/api/admin/privacy/purposes/{id:guid}</c>: Change a purpose (optionally asking every user again).</summary>
public sealed record UpdateCommandConsentPurposes(Guid Id, ConsentPurposeInputContracts Input) : ICommandCqrs<OutcomeCqrs>;
