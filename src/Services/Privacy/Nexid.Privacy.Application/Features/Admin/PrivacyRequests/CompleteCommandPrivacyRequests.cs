using System.Text;
using Nexid.Common.Cqrs;
using Nexid.Privacy.Application.Contracts;

namespace Nexid.Privacy.Application.Features.Admin.PrivacyRequests;

/// <summary>POST <c>/api/admin/privacy/requests/{id:guid}/complete</c>: Complete a privacy request.</summary>
public sealed record CompleteCommandPrivacyRequests(Guid Id, NotesInputContracts Input) : ICommandCqrs<DsarStatusResponseContracts>;
