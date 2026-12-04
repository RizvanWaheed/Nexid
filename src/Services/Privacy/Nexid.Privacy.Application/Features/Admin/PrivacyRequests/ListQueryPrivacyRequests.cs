using System.Text;
using Nexid.Common.Cqrs;
using Nexid.Privacy.Application.Contracts;
using Nexid.Auth.SharedKernel;

namespace Nexid.Privacy.Application.Features.Admin.PrivacyRequests;

/// <summary>GET <c>/api/admin/privacy/requests</c>: List privacy requests.</summary>
public sealed record ListQueryPrivacyRequests(DsarStatusDomain? Status) : IQueryCqrs<IEnumerable<DsarListItemContracts>>;
