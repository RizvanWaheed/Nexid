using System.Text.Json.Nodes;
using Nexid.Auth.Auditing;
using Nexid.Auth.Clients;
using Nexid.Auth.Contracts;
using Nexid.Protocol.Scim.Application.Contracts;
using Nexid.Protocol.Scim.Domain;
using Nexid.Auth.SharedKernel;

namespace Nexid.Protocol.Scim.Application.Services;

/// <summary>SCIM 2.0 Users and Groups (RFC 7644) over the Directory's provisioning API.</summary>
public sealed class ScimResourceService(IProvisioningClientClientContracts directory, IAuditPublisherAuditing audit)
{
    public async Task<JsonObject> ListUsersAsync(ScimCallerContracts caller, string? filter, int? startIndex, int? count, CancellationToken ct)
    {
        var query = ScimQueryTranslatorServices.Users(filter, startIndex, count);
        var page = await Call(() => directory.QueryUsersAsync(query, ct));
        return ScimJsonServices.List(page.Items.Select(u => ScimUserMapperServices.ToResource(u, caller.BaseUrl)), page.Total, query.StartIndex);
    }

    public async Task<ProvisionedUserContracts> GetUserAsync(Guid id, CancellationToken ct) =>
        await Call(() => directory.GetUserAsync(id, ct)) ?? throw ScimException.NotFound("User");

    public async Task<ProvisionedUserContracts> CreateUserAsync(ScimCallerContracts caller, JsonObject body, CancellationToken ct)
    {
        var request = ScimUserMapperServices.ToRequest(ScimUserMapperServices.FromResource(body), caller.ClientId);
        var user = await Call(() => directory.CreateUserAsync(request, ct));
        Audit("scim.user.created", caller, user.Id);
        return user;
    }

    public async Task<ProvisionedUserContracts> ReplaceUserAsync(ScimCallerContracts caller, Guid id, JsonObject body, CancellationToken ct)
    {
        await GetUserAsync(id, ct);
        var user = await Call(() => directory.ReplaceUserAsync(id, ScimUserMapperServices.ToRequest(ScimUserMapperServices.FromResource(body), caller.ClientId), ct));
        Audit("scim.user.replaced", caller, id);
        return user;
    }

    public async Task<ProvisionedUserContracts> PatchUserAsync(ScimCallerContracts caller, Guid id, JsonObject patch, CancellationToken ct)
    {
        var current = await GetUserAsync(id, ct);
        var state = ScimUserMapperServices.FromUser(current);
        ScimUserMapperServices.ApplyPatch(state, patch);
        var user = await Call(() => directory.ReplaceUserAsync(id, ScimUserMapperServices.ToRequest(state, caller.ClientId), ct));
        Audit("scim.user.patched", caller, id);
        return user;
    }

    public async Task DeleteUserAsync(ScimCallerContracts caller, Guid id, CancellationToken ct)
    {
        await GetUserAsync(id, ct);
        await Call(async () =>
        {
            await directory.DeleteUserAsync(id, ct);
            return true;
        });
        Audit("scim.user.deleted", caller, id);
    }

    public async Task<JsonObject> ListGroupsAsync(ScimCallerContracts caller, string? filter, int? startIndex, int? count, bool includeMembers, CancellationToken ct)
    {
        var query = ScimQueryTranslatorServices.Groups(filter, startIndex, count);
        var page = await Call(() => directory.QueryGroupsAsync(query, ct));
        return ScimJsonServices.List(page.Items.Select(g => ScimGroupMapperServices.ToResource(g, caller.BaseUrl, includeMembers)), page.Total, query.StartIndex);
    }

    public async Task<ProvisionedGroupContracts> GetGroupAsync(Guid id, CancellationToken ct) =>
        await Call(() => directory.GetGroupAsync(id, ct)) ?? throw ScimException.NotFound("Group");

    public async Task<ProvisionedGroupContracts> CreateGroupAsync(ScimCallerContracts caller, JsonObject body, CancellationToken ct)
    {
        var group = await Call(() => directory.CreateGroupAsync(ScimGroupMapperServices.FromResource(body, caller.ClientId, replaceMembers: false), ct));
        Audit("scim.group.created", caller, group.Id);
        return group;
    }

    public async Task<ProvisionedGroupContracts> ReplaceGroupAsync(ScimCallerContracts caller, Guid id, JsonObject body, CancellationToken ct)
    {
        await GetGroupAsync(id, ct);
        var group = await Call(() => directory.ReplaceGroupAsync(id, ScimGroupMapperServices.FromResource(body, caller.ClientId, replaceMembers: true), ct));
        Audit("scim.group.replaced", caller, id);
        return group;
    }

    public async Task<ProvisionedGroupContracts> PatchGroupAsync(ScimCallerContracts caller, Guid id, JsonObject patch, CancellationToken ct)
    {
        var current = await GetGroupAsync(id, ct);
        var (displayName, externalId, externalIdChanged, add, remove, replaceAll) = ScimGroupMapperServices.ApplyPatch(patch);
        var group = current;
        if (displayName is not null || externalIdChanged || replaceAll is not null)
            group = await Call(() => directory.ReplaceGroupAsync(id, new ProvisionGroupRequestContracts(displayName ?? current.DisplayName,
                externalIdChanged ? externalId : current.ExternalId, replaceAll, caller.ClientId), ct));
        if (add.Count > 0 || remove.Count > 0) group = await Call(() => directory.ChangeMembersAsync(id, new GroupMembersChangeContracts(add, remove), ct));
        Audit("scim.group.patched", caller, id);
        return group;
    }

    public async Task DeleteGroupAsync(ScimCallerContracts caller, Guid id, CancellationToken ct)
    {
        await GetGroupAsync(id, ct);
        await Call(async () =>
        {
            await directory.DeleteGroupAsync(id, ct);
            return true;
        });
        Audit("scim.group.deleted", caller, id);
    }

    /// <summary>Translates Directory errors into SCIM errors.</summary>
    private static async Task<T> Call<T>(Func<Task<T>> action)
    {
        try
        {
            return await action();
        }
        catch (RemoteServiceExceptionDomain ex)
        {
            throw ex.StatusCode switch
            {
                404 => ScimException.NotFound("Resource"),
                409 => ScimException.Uniqueness(ex.Message),
                400 or 422 => ScimException.InvalidValue(ex.Message),
                403 when ex.Code == "plan_limit" => new ScimException(403, null, ex.Message),
                _ => new ScimException(502, null, "The directory is unavailable."),
            };
        }
    }

    private void Audit(string action, ScimCallerContracts caller, Guid target) =>
        audit.Enqueue(new AuditEntryAuditing(action) { ActorType = "scim_client", ActorId = caller.ClientId.ToString(), TargetType = "user", TargetId = target.ToString() });
}
