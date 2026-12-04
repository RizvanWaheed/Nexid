using System.Text;
using Nexid.Common.Cqrs;
using Nexid.Privacy.Application.Contracts;

namespace Nexid.Privacy.Application.Features.Admin.PrivacyRequests;

/// <summary>POST <c>/api/admin/privacy/requests/{id:guid}/reject</c>: Reject a privacy request.</summary>
public sealed record RejectCommandPrivacyRequests(Guid Id, NotesInputContracts Input) : ICommandCqrs<OutcomeCqrs>;
