using System.Text;
using Nexid.Common.Cqrs;

namespace Nexid.Privacy.Application.Features.Admin.PrivacyRequests;

/// <summary>GET <c>/api/admin/privacy/requests/{id:guid}/export</c>: Download the data export of a request.</summary>
public sealed record DownloadExportQueryPrivacyRequests(Guid Id) : IQueryCqrs<OutcomeCqrs>;
