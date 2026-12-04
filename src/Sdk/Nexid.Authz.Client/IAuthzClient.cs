namespace Nexid.Authz.Client;

/// <summary>Client of the Nexid Authorization decision point (AuthZEN 1.0).</summary>
public interface IAuthzClient
{
    /// <summary>One decision. Transport and server errors yield <c>decision:false</c> (fail closed), never an exception.</summary>
    Task<AccessDecisionModel> EvaluateAsync(AccessRequestModel request, CancellationToken ct = default);

    /// <summary>Several decisions in one call; on failure every entry is denied.</summary>
    Task<BatchAccessResponseModel> EvaluateManyAsync(BatchAccessRequestModel request, CancellationToken ct = default);
}

public static class AuthzClientExtensions
{
    /// <summary><c>await authz.IsAllowedAsync(SubjectModel.User(id), "read", new ResourceModel("document", docId))</c>.</summary>
    public static async Task<bool> IsAllowedAsync(this IAuthzClient client, SubjectModel subject, string action, ResourceModel resource,
        Dictionary<string, object?>? context = null, CancellationToken ct = default) =>
        (await client.EvaluateAsync(new AccessRequestModel(subject, new AccessActionModel(action), resource, context), ct)).Decision;
}
