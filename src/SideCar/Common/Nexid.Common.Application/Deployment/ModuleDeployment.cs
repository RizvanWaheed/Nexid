namespace Nexid.Common.Deployment;

/// <summary>
/// One deployable module: a microservice, named as its container / Aspire resource / Compose profile.
/// <paramref name="Requires"/> are deployed with it automatically (OIDC brings OAuth, which holds the token store).
/// </summary>
public sealed record ModuleDeployment(string Name, ModuleKindDeployment Kind, string Title, IReadOnlyList<string> Requires)
{
    public bool IsCore => Kind == ModuleKindDeployment.Core;
}
