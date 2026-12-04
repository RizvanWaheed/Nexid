using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Contracts;

/// <summary>Shape validation of engine requests (the same rules in every engine).</summary>
public static class EngineRequestsContracts
{
    public const int MaxBatch = 200;

    public static EngineCheckRequestContracts Validate(EngineCheckRequestContracts r)
    {
        if (r.Subject is null || !Identifiers.IsType(r.Subject.Type) || !Identifiers.IsId(r.Subject.Id))
            throw new DomainValidationExceptionDomain("subject.type and subject.id are required.");
        if (r.Resource is null || !Identifiers.IsType(r.Resource.Type) || !Identifiers.IsId(r.Resource.Id))
            throw new DomainValidationExceptionDomain("resource.type and resource.id are required.");
        if (r.Action is null || !Identifiers.IsAction(r.Action.Name))
            throw new DomainValidationExceptionDomain("action.name is required.");
        return r;
    }
}
