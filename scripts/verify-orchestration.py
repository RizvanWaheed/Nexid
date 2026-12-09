#!/usr/bin/env python3
"""Static verification of the local orchestration (Aspire AppHost) and the container definitions (Compose, Swarm).

Runs without the .NET SDK, Docker or a network, so it can gate a change before anything is built:

  python3 scripts/verify-orchestration.py            # report, exit 1 on any error
  python3 scripts/verify-orchestration.py --verbose  # also list what was checked

What it checks (the same rules are enforced in C# by tests/Nexid.Tests/Hosting/AspireAppHostTestsHosting.cs where they can be):
  1. resources   every AddDotnetProject path exists, is an ASP.NET Core project with Program.cs, and the resource names are
                 exactly ServiceNames.All (identity) + ServiceNames.Authorization
  2. ports       launch ports of every orchestrated project are unique and clear of the fixed host ports
  3. settings    every WithEnvironment("A__B__C") key maps to a configuration section (Section = "A:B") with property C,
                 in the platform the target project belongs to (identity or authorization)
  4. calls       every service the code calls (identity internal clients, authorization engine/fact/profile clients, the
                 identity → authorization bridge, gateway routes) is referenced by the caller, so Aspire injects its address
  5. data        each project gets the connection strings its platform reads (Nexid | Authz, and Redis)
  6. health      the AppHost health-check path is mapped by the project's service defaults
  7. waits       the WaitFor graph has no cycle (a cycle never starts)
  8. keys        the development signing keys of the authorization services and of the identity bridge are identical, and the
                 authorization services trust the gateway origin as token issuer
  9. compose     docker-compose.yml and deploy/docker-stack.yml run the same services; every service-specific environment key
                 maps to a setting; every `build.args.PROJECT` exists
  10. toolchain global.json SDK = Dockerfile SDK image, runtime image = $(NexidRuntimePackageVersion), base images pinned;
                 runtime-aligned packages share one version, Aspire packages share one version, no prereleases or .NET 11
                 packages, every PackageReference is centrally versioned and used, xunit.v3 projects are executables on
                 Microsoft.Testing.Platform; Node.js image, CI and web/package.json engines agree; one Angular version
  11. naming    every top-level type ends with the name of its folder (or its singular), files are named after their type
  12. xml       every .csproj/.props/.targets/.slnx/.config is well-formed XML (no '--' inside comments)
"""
from __future__ import annotations

import json
import re
import sys
from collections import defaultdict
from pathlib import Path

REPO = Path(__file__).resolve().parents[1]
SRC = REPO / "src"
# Authorization services live beside the identity services as src/Services/Authz.<Model>; the SDK in src/Sdk.
AUTHZ_SERVICES = sorted(p for p in (SRC / "Services").glob("Authz.*") if p.is_dir())
AUTHZ_SDK = SRC / "Sdk" / "Nexid.Authz.Client"
# Building blocks of both platforms share src/SideCar: Nexid.Authz.* belong to the authorization services.
BB = SRC / "SideCar"
# Nexid.Common.* (src/SideCar/Common) are platform-neutral and used by both.
AUTHZ_BB_DIR = BB / "Authorization"
IDENTITY_BB_DIR = BB / "Authentication"
AUTHZ_BB = sorted(p for p in AUTHZ_BB_DIR.glob("Nexid.Authz.*") if p.is_dir())
COMMON_BB = BB / "Common"
IDENTITY_BB = sorted(p for p in IDENTITY_BB_DIR.glob("Nexid.Auth.*") if p.is_dir())
AUTHZ_ROOTS = [*AUTHZ_SERVICES, AUTHZ_SDK, *AUTHZ_BB]
APPHOST = SRC / "Aspire" / "Nexid.AppHost" / "AppHost.cs"
VERBOSE = "--verbose" in sys.argv

errors: list[str] = []
notes: list[str] = []


def error(area: str, message: str) -> None:
    errors.append(f"[{area}] {message}")


def note(area: str, message: str) -> None:
    notes.append(f"[{area}] {message}")


def read(p: Path) -> str:
    return p.read_text(encoding="utf-8", errors="ignore")


def strip_comments(code: str) -> str:
    code = re.sub(r"/\*.*?\*/", "", code, flags=re.S)
    return re.sub(r"(?m)//.*$", "", code)


def cs_files(*roots: Path):
    for root in roots:
        for f in root.rglob("*.cs"):
            if "/obj/" not in str(f) and "/bin/" not in str(f):
                yield f


# --------------------------------------------------------------------------- model of the AppHost
app = strip_comments(read(APPHOST))

ServiceNames = read(IDENTITY_BB_DIR / "Nexid.Auth.Application" / "ServiceNames.cs")
consts = dict(re.findall(r'const string (\w+) = "([a-z-]+)"', ServiceNames))


def name_list(field: str) -> list[str]:
    m = re.search(field + r"\s*=\s*\[(.*?)\];", ServiceNames, re.S)
    return [consts[x.strip()] for x in m.group(1).split(",") if x.strip()] if m else []


identity_names = name_list("All")
authz_names = name_list("Authorization")

resources: dict[str, dict] = {}
for m in re.finditer(r'\bService\("([a-z-]+)",\s*"([^"]+)"\)', app):
    resources[m.group(1)] = {"path": SRC / m.group(2), "platform": "identity"}
authz_models = re.findall(r'\bAuthzService\("([a-z]+)",\s*"([^"]+)"\)', app)
for model, rel in authz_models:
    resources[f"authz-{model}"] = {"path": SRC / rel, "platform": "authorization", "model": model}

# environment set for every resource of a platform (inside the Service / AuthzService helpers)
def helper_body(name: str) -> str:
    # Service returns the builder (null when the module is not deployed); AuthzService is void.
    m = re.search(r"(?:IResourceBuilder<DotnetProjectResource>\??|void)\s+" + name
                  + r"\(.*?\)\s*\{(.*?)\n\s*(?:return service;|authzServices\.Add\()", app, re.S)
    return m.group(1) if m else ""


common_env = {"identity": re.findall(r'WithEnvironment\("([^"]+)"', helper_body("Service")),
              "authorization": re.findall(r'WithEnvironment\("([^"]+)"', helper_body("AuthzService"))}
common_refs = {"identity": re.findall(r'WithReference\([^,()]+,\s*connectionName:\s*"(\w+)"\)', helper_body("Service")),
               "authorization": re.findall(r'WithReference\([^,()]+,\s*connectionName:\s*"(\w+)"\)', helper_body("AuthzService"))}
health = {"identity": re.findall(r'WithHttpHealthCheck\("([^"]+)"\)', helper_body("Service")),
          "authorization": re.findall(r'WithHttpHealthCheck\("([^"]+)"\)', helper_body("AuthzService"))}

# per-resource environment: Service("x", ...).WithEnvironment(...) chains
specific_env: dict[str, list[str]] = defaultdict(list)
for m in re.finditer(r'(?:var\s+(\w+)\s*=\s*)?\bService\("([a-z-]+)",\s*"[^"]+"\)((?:\s*\.\w+\((?:[^()]|\([^()]*\))*\))*)\s*;', app):
    specific_env[m.group(2)] += re.findall(r'WithEnvironment\("([^"]+)"', m.group(3))
    if m.group(1):
        for v in re.finditer(re.escape(m.group(1)) + r'\.WithEnvironment\("([^"]+)"', app):
            specific_env[m.group(2)].append(v.group(1))
for m in re.finditer(r'services\["(\w+)"\]\.WithEnvironment\("([^"]+)"', app):
    specific_env[m.group(1)].append(m.group(2))

# references between resources
refs: dict[str, set[str]] = defaultdict(set)
identity_all_to_all = bool(re.search(r"foreach \(var \(name, service\) in services\)\s*foreach \(var \(other, target\) in services\)\s*if \(other != name\) service\.WithReference\(target\);", app))
authz_all_to_all = bool(re.search(r"foreach \(var \(name, service\) in authzServices\)\s*foreach \(var \(other, target\) in authzServices\)\s*if \(other != name\) service\.WithReference\(target\);", app))
identity_services = [n for n, r in resources.items() if r["platform"] == "identity" and n != "gateway"]
authz_services = [n for n, r in resources.items() if r["platform"] == "authorization"]
if identity_all_to_all:
    for a in identity_services:
        refs[a] |= {b for b in identity_services if b != a}
if authz_all_to_all:
    for a in authz_services:
        refs[a] |= {b for b in authz_services if b != a}
bridge = re.search(r'foreach \(var bridge in new\[\] \{([^}]*)\}\)\s*if \(services\.TryGetValue\(bridge, out var \w+\)\) \w+\.WithReference\(authzServices\["([a-z-]+)"\]\)', app)
if bridge:
    for b in re.findall(r'"(\w+)"', bridge.group(1)):
        refs[b].add(bridge.group(2))
if re.search(r'foreach \(var \(name, service\) in services\)\s*if \(name != "gateway"\) gateway\.WithReference\(service\)', app):
    refs["gateway"] |= set(identity_services)
if re.search(r"foreach \(var \(_, service\) in authzServices\)\s*gateway\.WithReference\(service\)", app):
    refs["gateway"] |= set(authz_services)

# waits
waits: dict[str, set[str]] = defaultdict(set)
for m in re.finditer(r'\bService\("([a-z-]+)",\s*"[^"]+"\)((?:\s*\.\w+\((?:[^()]|\([^()]*\))*\))*)', app):
    for w in re.findall(r"\.WaitFor\((\w+)\)", m.group(2)):
        waits[m.group(1)].add(w)
if re.search(r"gateway\.WithReference\(service\)\.WaitFor\(service\)", app):
    waits["gateway"] |= set(identity_services)
var_of = {m.group(1): m.group(2) for m in re.finditer(r'var\s+(\w+)\s*=\s*Service\("([a-z-]+)"', app)}


# --------------------------------------------------------------------------- 1. resources
for name, r in sorted(resources.items()):
    p = r["path"]
    if not p.exists():
        error("resources", f"{name}: {p.relative_to(REPO)} does not exist")
        continue
    csproj = read(p)
    if 'Sdk="Microsoft.NET.Sdk.Web"' not in csproj:
        error("resources", f"{name}: {p.name} is not an ASP.NET Core project (Microsoft.NET.Sdk.Web)")
    if not (p.parent / "Program.cs").exists():
        error("resources", f"{name}: no Program.cs next to {p.name}")
    r["dir"] = p.parent
expected = set(identity_names) | set(authz_names)
got = set(resources)
for n in sorted(expected - got):
    error("resources", f"{n} is in ServiceNames but not orchestrated")
for n in sorted(got - expected):
    error("resources", f"{n} is orchestrated but not in ServiceNames")
if VERBOSE:
    note("resources", f"{len(resources)} projects: {len(identity_services) + 1} identity (incl. gateway), {len(authz_services)} authorization")

# --------------------------------------------------------------------------- 2. ports
FIXED = {8080: "gateway public port", 4200: "Angular dev server", 3389: "LDAP listener", 1812: "RADIUS",
         15180: "Aspire dashboard", 19180: "Aspire OTLP", 20180: "Aspire resource service"}
ports: dict[int, str] = {}
for name, r in sorted(resources.items()):
    launch = r.get("dir", Path("/nonexistent")) / "Properties" / "launchSettings.json"
    if not launch.exists():
        error("ports", f"{name}: no Properties/launchSettings.json")
        continue
    profiles = json.loads(read(launch)).get("profiles", {})
    url = (profiles.get("http") or next(iter(profiles.values()), {})).get("applicationUrl", "")
    m = re.search(r"http://localhost:(\d+)", url)
    if not m:
        error("ports", f"{name}: no http applicationUrl in launchSettings.json")
        continue
    port = int(m.group(1))
    if name == "gateway":
        continue  # the AppHost pins the gateway endpoint to Nexid:GatewayPort
    if port in ports:
        error("ports", f"{name} and {ports[port]} both use port {port}")
    if port in FIXED:
        error("ports", f"{name} uses port {port}, reserved for the {FIXED[port]}")
    ports[port] = name
if VERBOSE:
    note("ports", f"{len(ports)} unique service ports: {min(ports)}–{max(ports)}")

# --------------------------------------------------------------------------- 3. settings
def option_classes(roots: list[Path], exclude: list[Path] = ()) -> dict[str, set[str]]:
    """Section → property names of every options class (Section constant) under the roots."""
    out: dict[str, set[str]] = defaultdict(set)
    for f in cs_files(*roots):
        if any(x in f.parents for x in exclude):
            continue
        code = strip_comments(read(f))
        for m in re.finditer(r"class\s+(\w+)\b[^{]*\{(.*?)\n\}", code, re.S):
            sec = re.search(r'const string Section = "([^"]+)"', m.group(2))
            if not sec:
                continue
            props = set(re.findall(r"public\s+(?:required\s+)?[\w<>\[\],?. ]+?\s+(\w+)\s*\{\s*get;", m.group(2)))
            out[sec.group(1)] |= props
    return out


identity_options = option_classes([SRC], exclude=AUTHZ_ROOTS)  # includes Nexid.Common.*
authz_options = option_classes([*AUTHZ_ROOTS, COMMON_BB])
# Sections bound by name without an options class.
identity_options.setdefault("Nexid", set()).update({"PublicOrigin", "AllowPublicSignup"})
GENERIC = {"ASPNETCORE_ENVIRONMENT", "DOTNET_ENVIRONMENT", "KRB5_KTNAME", "KRB5_CONFIG", "ASPNETCORE_URLS", "APP_DLL",
           "NEXID_INTERNAL_KEY_FILE", "NEXID_DB_PASSWORD_FILE", "AUTHZ_INTERNAL_KEY_FILE", "OTEL_EXPORTER_OTLP_ENDPOINT",
           "BIO_TEMPLATE_KEY_FILE", "BIO_TEMPLATE_KEY_ID", "BIO_TEMPLATE_PREVIOUS_KEYS_FILE",  # swarm-entrypoint.sh
           "Nexid__Modules"}  # read by DeployedModulesDeployment.From (both platforms), checked in section "modules" below


def setting_problem(key: str, platform: str, options: dict[str, set[str]] | None = None) -> str | None:
    if key in GENERIC or key.startswith(("ConnectionStrings__", "Services__", "services__", "Logging__", "Kestrel__")):
        return None
    options = options or (authz_options if platform == "authorization" else identity_options)
    parts = [p for p in key.split("__") if not p.isdigit()]
    for cut in range(len(parts) - 1, 0, -1):
        section = ":".join(parts[:cut])
        if section in options:
            prop = parts[cut]
            if prop in options[section] or any(prop.lower() == x.lower() for x in options[section]):
                return None
            return f"{key}: section {section} has no property {prop} (has {', '.join(sorted(options[section]))})"
    return f"{key}: no configuration section matches"


for name, r in sorted(resources.items()):
    keys = list(common_env.get(r["platform"], [])) if name != "gateway" else list(common_env["identity"])
    keys += specific_env.get(name, [])
    for key in keys:
        if (problem := setting_problem(key, r["platform"])):
            error("settings", f"{name}: {problem}")
# bridge keys set on identity services refer to the identity options
if VERBOSE:
    note("settings", f"{len(identity_options)} identity and {len(authz_options)} authorization configuration sections")

# --------------------------------------------------------------------------- 4. calls
def svc_of(f: Path) -> str | None:
    parts = f.relative_to(SRC).parts
    if parts[0] == "Gateway":
        return "gateway"
    if parts[0] != "Services":
        return None
    folder = parts[1]
    if folder.startswith("Authz."):
        return "authz-" + folder[len("Authz."):].lower()
    if folder == "Protocol.Shared":
        return None
    table = {"Session": "session", "Auth.Password": "password", "Auth.Totp": "totp", "Auth.Otp": "otp", "Auth.Passkey": "passkey",
             "Auth.Federation": "federation", "Auth.Ldap": "ldap", "Auth.Kerberos": "kerberos", "AppRegistry": "appregistry",
             "Protocol.Oidc": "oidc", "Protocol.OAuth": "oauth", "Protocol.Saml": "saml", "Protocol.WsFederation": "wsfed",
             "Protocol.LdapServer": "ldapserver", "Protocol.Radius": "radius", "Protocol.Scim": "scim", "Directory": "directory",
             "Tenant": "tenant", "Governance": "governance", "Audit": "audit", "Privacy": "privacy"}
    return table.get(folder)


calls: dict[str, set[str]] = defaultdict(set)
const_by_field = {k: v for k, v in consts.items()}
authz_consts = dict(re.findall(r'const string (\w+) = "([a-z]+)"', read(AUTHZ_BB_DIR / "Nexid.Authz.Application" / "ServiceNames.cs")))
for f in cs_files(SRC / "Services"):
    s = svc_of(f)
    if not s or s.startswith("authz-"):  # authorization services: next loop
        continue
    code = strip_comments(read(f))
    for m in re.finditer(r"(?:Add\w*Client\w*<[^>]*>|BaseAddress)\(\s*\w+\s*,\s*ServiceNames\.(\w+)", code):
        if m.group(1) in const_by_field:
            calls[s].add(const_by_field[m.group(1)])
    if "AddAuthorizationPlatform(" in code:
        calls[s].add("authz-decision")
for f in (f for root in AUTHZ_SERVICES for f in cs_files(root)):
    s = svc_of(f)
    code = strip_comments(read(f))
    if "IEngineClient" in code and s == "authz-decision" and "class HttpEngineClient" in code:
        calls[s] |= {"authz-rbac", "authz-groups", "authz-abac", "authz-rebac"}
    if "RequireModel(" in code and s != "authz-decision":
        calls[s].add("authz-decision")
    if "AddSubjectFacts(" in code:
        calls[s] |= {"authz-groups", "authz-rbac"} - {s}
gateway_routes = strip_comments(read(SRC / "Gateway" / "Nexid.Gateway" / "Routing" / "ServiceRoutesRouting.cs"))
for field in set(re.findall(r"ServiceNames\.(\w+)", gateway_routes)):
    if field in const_by_field:
        calls["gateway"].add(const_by_field[field])

for caller, targets in sorted(calls.items()):
    if caller not in resources:
        continue
    for t in sorted(targets):
        if t not in resources:
            error("calls", f"{caller} calls {t}, which is not orchestrated")
        elif t not in refs.get(caller, set()):
            error("calls", f"{caller} calls {t} but does not reference it (no services__{t}__http__0 injected)")
if VERBOSE:
    note("calls", f"{sum(len(v) for v in calls.values())} caller → callee pairs checked")

# --------------------------------------------------------------------------- 5. data
def connection_names(platform: str) -> set[str]:
    roots = AUTHZ_BB if platform == "authorization" else IDENTITY_BB
    names = set()
    for f in cs_files(*roots):
        code = strip_comments(read(f))
        names |= set(re.findall(r'GetConnectionString\("(\w+)"\)', code))
        # Default connection string of the platform's DatabasePlatformPersistence (the Common options class has no say).
        names |= set(re.findall(r'public override string ConnectionStringName => "(\w+)"', code))
    return names


for platform in ("identity", "authorization"):
    needed = connection_names(platform)
    given = set(common_refs[platform])
    for n in sorted(needed - given):
        error("data", f"{platform} services read ConnectionStrings:{n} but the AppHost does not provide it")
    if VERBOSE:
        note("data", f"{platform}: ConnectionStrings {', '.join(sorted(given))}")

# --------------------------------------------------------------------------- 6. health
defaults = {"identity": read(IDENTITY_BB_DIR / "Nexid.Auth.Web" / "Hosting" / "NexidServiceDefaultsHosting.cs"),
            "authorization": read(AUTHZ_BB_DIR / "Nexid.Authz.Web" / "Hosting" / "AuthzServiceDefaultsHosting.cs")}
for platform, paths in health.items():
    for p in paths:
        if f'MapHealthChecks("{p}"' not in defaults[platform]:
            error("health", f"{platform}: the AppHost probes {p}, which the service defaults do not map")

# --------------------------------------------------------------------------- 7. waits
infra_waits = {"redis", "database"}
graph = {n: {var_of.get(w, w) for w in ws} for n, ws in waits.items()}
state: dict[str, int] = {}


def visit(n: str, path: list[str]) -> None:
    state[n] = 1
    for w in graph.get(n, ()):
        if state.get(w) == 1:
            error("waits", "WaitFor cycle: " + " → ".join(path + [n, w]))
        elif state.get(w) is None:
            visit(w, path + [n])
    state[n] = 2


for n in list(graph):
    if n not in state:
        visit(n, [])

# --------------------------------------------------------------------------- 8. keys
k1 = re.search(r'DevelopmentKey = "([^"]+)"', read(AUTHZ_BB_DIR / "Nexid.Authz.Infrastructure" / "Security" / "InternalTokenOptionsSecurity.cs"))
k2 = re.search(r'DevelopmentKey = "([^"]+)"', read(IDENTITY_BB_DIR / "Nexid.Auth.Infrastructure" / "Authorization" / "AuthorizationPlatformOptionsAuthorization.cs"))
if not (k1 and k2) or k1.group(1) != k2.group(1):
    error("keys", "the development keys of the authorization services and of the identity bridge differ: token entitlements and the console profile fail in Development")
if "Authz__Authentication__Authority\", publicOrigin" not in app:
    error("keys", "the authorization services do not take the gateway origin (publicOrigin) as token issuer")
aud_bridge = re.search(r'Audience = "([^"]+)"', read(IDENTITY_BB_DIR / "Nexid.Auth.Infrastructure" / "Authorization" / "AuthorizationPlatformClientAuthorization.cs"))
aud_authz = re.search(r'Audience = "([^"]+)"', read(AUTHZ_BB_DIR / "Nexid.Authz.Infrastructure" / "Security" / "InternalTokenOptionsSecurity.cs"))
if not (aud_bridge and aud_authz) or aud_bridge.group(1) != aud_authz.group(1):
    error("keys", "the bridge's service-token audience differs from the authorization services'")

else_block = re.search(r"\}\s*else\s*\{(.*?)\n\}", app[app.find("Nexid:Authorization"):], re.S)
for caller in sorted(c for c, t in calls.items() if "authz-decision" in t and not c.startswith("authz-") and c != "gateway"):
    if not else_block or f'"{caller}"' not in else_block.group(1) or "Nexid__Authorization__Enabled" not in else_block.group(1):
        error("keys", f"with Nexid:Authorization=false, {caller} still calls authz-decision (set Nexid__Authorization__Enabled=false on it)")

# --------------------------------------------------------------------------- 9. compose and swarm
try:
    import yaml  # type: ignore
except ImportError:  # pragma: no cover
    yaml = None
if yaml is None:
    note("compose", "PyYAML not installed: compose checks skipped")
else:
    compose = yaml.safe_load(read(REPO / "docker-compose.yml"))
    stack = yaml.safe_load(read(REPO / "deploy" / "docker-stack.yml"))
    infra = {"postgres", "sqlserver", "oracle", "mysql", "redis", "nginx", "web", "keepalived"}
    c_svcs = {k for k in compose["services"] if k not in infra}
    s_svcs = {k for k in stack["services"] if k not in infra}
    for n in sorted(expected - c_svcs):
        error("compose", f"docker-compose.yml does not run {n}")
    for n in sorted(expected - s_svcs):
        error("compose", f"deploy/docker-stack.yml does not run {n}")
    for n in sorted(c_svcs - expected):
        error("compose", f"docker-compose.yml runs {n}, unknown to ServiceNames")
    for file, doc in (("docker-compose.yml", compose), ("deploy/docker-stack.yml", stack)):
        for name, svc in doc["services"].items():
            if name in infra or name not in expected:
                continue
            platform = "authorization" if name.startswith("authz-") else "identity"
            env = svc.get("environment") or {}
            for key in (env if isinstance(env, dict) else [e.split("=")[0] for e in env]):
                if (problem := setting_problem(key, platform)):
                    error("compose", f"{file} {name}: {problem}")
            build = svc.get("build") or {}
            project = (build.get("args") or {}).get("PROJECT") if isinstance(build, dict) else None
            if project and not (REPO / project).exists():
                error("compose", f"{file} {name}: build PROJECT {project} does not exist")

# --------------------------------------------------------------------------- 10. toolchain and packages
props = read(REPO / "Directory.Packages.props")
prop_values = dict(re.findall(r"<(Nexid\w+)>([^<]+)</\1>", props))
declared = dict(re.findall(r'<PackageVersion Include="([^"]+)" Version="([^"]+)"', props))
global_json = json.loads(read(REPO / "global.json"))
dockerfile = read(REPO / "Dockerfile")
docker_args = dict(re.findall(r"(?m)^ARG (\w+)=(\S+)", dockerfile))
runtime = prop_values.get("NexidRuntimePackageVersion")

sdk = global_json.get("sdk", {}).get("version")
if docker_args.get("DOTNET_SDK_VERSION") != sdk:
    error("toolchain", f"Dockerfile DOTNET_SDK_VERSION={docker_args.get('DOTNET_SDK_VERSION')} but global.json sdk.version={sdk}")
if docker_args.get("DOTNET_RUNTIME_VERSION") != runtime:
    error("toolchain", f"Dockerfile DOTNET_RUNTIME_VERSION={docker_args.get('DOTNET_RUNTIME_VERSION')} but NexidRuntimePackageVersion={runtime}")
for image in re.findall(r"(?m)^FROM (mcr\.microsoft\.com/dotnet/\S+|node:\S+)", dockerfile):
    if "${" not in image:
        error("toolchain", f"Dockerfile base image {image} is not pinned by a build argument")

RUNTIME_ALIGNED = re.compile(r"^(Microsoft\.AspNetCore\.|Microsoft\.EntityFrameworkCore\.|Microsoft\.Extensions\.|System\.)")
NOT_RUNTIME_ALIGNED = {"Microsoft.Extensions.Http.Resilience"}  # dotnet/extensions numbering
for package, version in sorted(declared.items()):
    if RUNTIME_ALIGNED.match(package) and package not in NOT_RUNTIME_ALIGNED and version != "$(NexidRuntimePackageVersion)":
        error("packages", f"{package} is runtime-aligned but pinned to {version}, not $(NexidRuntimePackageVersion)")
    if package.startswith("Aspire.") and version != "$(NexidAspireVersion)":
        error("packages", f"{package} must use $(NexidAspireVersion) (one Aspire version per AppHost)")
    resolved = prop_values.get(version[2:-1], version) if version.startswith("$(") else version
    if re.search(r"-(alpha|beta|preview|rc|pre)", resolved, re.I):
        error("packages", f"{package} {resolved} is a prerelease")
    if package.startswith(("Microsoft.", "System.")) and resolved.startswith("11."):
        error("packages", f"{package} {resolved} belongs to .NET 11 and pulls Microsoft.Extensions 11 into net10.0")

used: dict[str, set[str]] = defaultdict(set)
for csproj in list(SRC.rglob("*.csproj")) + list((REPO / "tests").rglob("*.csproj")) + list((REPO / "examples").rglob("*.csproj")):
    text = read(csproj)
    for m in re.finditer(r'<PackageReference\s+Include="([^"]+)"([^>]*)>', text):
        used[m.group(1)].add(str(csproj.relative_to(REPO)))
        if "Version=" in m.group(2):
            error("packages", f"{csproj.relative_to(REPO)}: {m.group(1)} has an inline Version (central package management)")
    if "xunit.v3" in text and "<OutputType>Exe</OutputType>" not in text:
        error("packages", f"{csproj.relative_to(REPO)}: xUnit.net v3 test projects must be OutputType Exe")
    if re.search(r'Include="(xunit|Microsoft\.NET\.Test\.Sdk|xunit\.runner\.visualstudio)"', text) and "xunit.v3" in text:
        error("packages", f"{csproj.relative_to(REPO)}: mixes xUnit.net v2/VSTest packages with xunit.v3")
for package in sorted(set(used) - set(declared)):
    error("packages", f"{package} is referenced ({', '.join(sorted(used[package]))}) but has no PackageVersion")
for package in sorted(set(declared) - set(used)):
    error("packages", f"{package} has a PackageVersion but no project references it")
if "xunit.v3" in declared and global_json.get("test", {}).get("runner") != "Microsoft.Testing.Platform":
    error("packages", "xunit.v3 (Microsoft.Testing.Platform v2) needs global.json test.runner = Microsoft.Testing.Platform on the .NET 10 SDK")

web = json.loads(read(REPO / "web" / "package.json"))
node = docker_args.get("NODE_VERSION", "")
engines = web.get("engines", {}).get("node", "")
if engines and not re.search(r"\^" + re.escape(node) + r"\.", engines):
    error("toolchain", f"Dockerfile NODE_VERSION={node} is outside web/package.json engines.node ({engines})")
ci = read(REPO / ".github" / "workflows" / "ci.yml")
ci_node = re.search(r"node-version:\s*(\d+)", ci)
if ci_node and ci_node.group(1) != node:
    error("toolchain", f"CI uses Node.js {ci_node.group(1)}, the image builds with {node}")
angular = {v for k, v in {**web.get("dependencies", {}), **web.get("devDependencies", {})}.items() if k.startswith("@angular/")}
if len(angular) > 1:
    error("packages", f"web/package.json mixes Angular versions: {', '.join(sorted(angular))}")
if "dotnet test Nexid.slnx" in ci and global_json.get("test", {}).get("runner") == "Microsoft.Testing.Platform":
    error("toolchain", "CI runs `dotnet test Nexid.slnx`; with Microsoft.Testing.Platform use `dotnet test --solution Nexid.slnx`")
if VERBOSE:
    note("toolchain", f"SDK {sdk}, runtime {runtime}, Node.js {node}, {len(declared)} central package versions")

# --------------------------------------------------------------------------- 11. naming
# Same rule as tests/Nexid.Tests/Architecture/TypeNamingTestsArchitecture.cs: a top-level type in a folder of its project
# ends with the folder name (or its singular); project-root files and Program are exempt; one-type files carry its name.
TOP_LEVEL_TYPE = re.compile(r"(?m)^(?:public |internal |file )?(?:(?:sealed|static|abstract|partial|readonly|ref) )*"
                            r"(?:record (?:class |struct )?|class |interface |enum |struct )(?P<name>[A-Z]\w*)")


def singular(word: str) -> str:
    if word.endswith("ies"): return word[:-3] + "y"
    if word.endswith("sses"): return word[:-2]
    if word.endswith("s") and not word.endswith("ss"): return word[:-1]
    return word


naming_checked = 0
for cs in sorted([*SRC.rglob("*.cs"), *(REPO / "tests").rglob("*.cs")]):
    if "/obj/" in str(cs) or "/bin/" in str(cs):
        continue
    names = TOP_LEVEL_TYPE.findall(read(cs))
    naming_checked += len(names)
    if not any(cs.parent.glob("*.csproj")):
        folder = re.sub(r"[^A-Za-z0-9]", "", cs.parent.name)
        folder = folder[:1].upper() + folder[1:]
        for name in names:
            if name != "Program" and not (name.endswith(folder) or name.endswith(singular(folder))):
                error("naming", f"{cs.relative_to(REPO)}: {name} must end with its folder name ({name}{folder})")
    if len(names) == 1 and names[0] != "Program" and names[0] != cs.stem.split("{")[0]:
        error("naming", f"{cs.relative_to(REPO)}: file is not named after its type {names[0]}")
if VERBOSE:
    note("naming", f"{naming_checked} top-level types follow <Name><Folder>")

# --------------------------------------------------------------------------- 12. xml
# MSBuild cannot load a project whose XML is malformed; "--" inside a comment is the classic case (e.g. "aspire run --project").
import xml.dom.minidom

xml_checked = 0
for pattern in ("*.csproj", "*.props", "*.targets", "*.slnx", "*.config", "*.resx", "*.runsettings"):
    for x in REPO.rglob(pattern):
        if any(part in ("node_modules", "bin", "obj", "html") for part in x.parts):
            continue
        xml_checked += 1
        text = read(x)
        for comment in re.findall(r"<!--(.*?)-->", text, re.S):
            if "--" in comment or comment.endswith("-"):
                error("xml", f"{x.relative_to(REPO)}: an XML comment contains '--' or ends with '-' (MSBuild will not load it)")
        try:
            xml.dom.minidom.parseString(text.encode("utf-8"))
        except Exception as e:  # noqa: BLE001
            error("xml", f"{x.relative_to(REPO)}: not well-formed XML ({e})")
if VERBOSE:
    note("xml", f"{xml_checked} MSBuild/XML files are well-formed")

# --------------------------------------------------------------------------- modules (deploy what you need)
# One catalogue (ModuleCatalogDeployment.cs) drives the services, the AppHost, the Compose profiles and the Swarm script.
catalog_code = read(SRC / "SideCar/Common/Nexid.Common.Application/Deployment/ModuleCatalogDeployment.cs")
catalog_consts = dict(re.findall(r'const string (\w+) = "([^"]+)";', catalog_code))
catalog_arrays = {n: [catalog_consts.get(x.strip(), x.strip().strip('"')) for x in b.split(",") if x.strip()]
                  for n, b in re.findall(r"string\[\] (\w+) = \[([^\]]*)\];", catalog_code)}
module_kind, module_requires = {}, {}
for mname, kind, req in re.findall(r'new\((\w+|"[^"]+"), ModuleKindDeployment\.(\w+), "[^"]*", (\w+|\[[^\]]*\])\)', catalog_code):
    mname = catalog_consts.get(mname, mname.strip('"'))
    module_kind[mname] = kind
    module_requires[mname] = catalog_arrays[req] if req in catalog_arrays else [r.strip().strip('"') for r in req.strip("[]").split(",") if r.strip()]
expected_modules = set(identity_names) | {"authz-" + m for m in ("decision", "rbac", "groups", "abac", "rebac")}
if set(module_kind) != expected_modules:
    error("modules", f"ModuleCatalogDeployment and the service names differ: missing {sorted(expected_modules - set(module_kind))}, "
                     f"extra {sorted(set(module_kind) - expected_modules)}")
for mname, reqs in module_requires.items():
    for r in reqs:
        if r not in module_kind:
            error("modules", f"{mname} requires unknown module {r}")
compose_data = yaml.safe_load(read(REPO / "docker-compose.yml")) if yaml else None
if compose_data:
    for mname, kind in module_kind.items():
        svc = compose_data["services"].get(mname)
        if svc is None:
            error("modules", f"docker-compose.yml has no service {mname}")
            continue
        profiles = set(svc.get("profiles") or [])
        if kind == "Core":
            if profiles:
                error("modules", f"docker-compose.yml {mname} is core and must have no profile (has {sorted(profiles)})")
            continue
        wanted = {mname, "all"} | {m for m, reqs in module_requires.items() if mname in reqs}
        if kind == "Authorization":
            wanted.add("authz")
        if not wanted <= profiles:
            error("modules", f"docker-compose.yml {mname}: profiles {sorted(profiles)} lack {sorted(wanted - profiles)}")
for f in ("docker-compose.yml", "deploy/docker-stack.yml"):
    text = read(REPO / f)
    if text.count("Nexid__Modules:") < 2:
        error("modules", f"{f}: both service anchors (identity and authorization) must set Nexid__Modules")
apphost_text = read(SRC / "Aspire/Nexid.AppHost/AppHost.cs")
if apphost_text.count('WithEnvironment("Nexid__Modules", modulesValue)') < 2:
    error("modules", "AppHost.cs: identity and authorization services must both get Nexid__Modules")
if "ModuleCatalogDeployment.cs" not in read(SRC / "Aspire/Nexid.AppHost/Nexid.AppHost.csproj"):
    error("modules", "Nexid.AppHost.csproj must link the module catalogue (Compile Include … Deployment/*.cs)")
if VERBOSE:
    note("modules", f"{len(module_kind)} modules ({sum(k == 'Core' for k in module_kind.values())} core): catalogue, Compose profiles, stack and AppHost agree")

# --------------------------------------------------------------------------- kubernetes (Helm chart and Kustomize)
# deploy/k8s and deploy/helm/nexid/files are generated from the catalogue by scripts/gen-k8s.py; they must be current.
import subprocess  # noqa: E402

k8s = subprocess.run([sys.executable, str(REPO / "scripts" / "gen-k8s.py"), "--check"], capture_output=True, text=True)
if k8s.returncode != 0:
    for line in (k8s.stdout + k8s.stderr).splitlines():
        if line.startswith("out of date") or "Error" in line or "differ" in line:
            error("kubernetes", line)
    if not any(e.startswith("[kubernetes]") for e in errors):
        error("kubernetes", "scripts/gen-k8s.py --check failed: " + (k8s.stderr or k8s.stdout).strip()[-300:])
helpers = read(REPO / "deploy" / "helm" / "nexid" / "templates" / "_helpers.tpl")
ignored = set(re.findall(r'"(\w+)"', re.search(r"IgnoredNames =\s*new HashSet<string>\(\[([^\]]*)\]", catalog_code).group(1)))
helm_ignored = set(re.findall(r'"(\w+)"', re.search(r'has \$name \(list ([^)]*)\)', helpers).group(1)))
if helm_ignored != ignored | {"core"}:
    error("kubernetes", f"_helpers.tpl ignores {sorted(helm_ignored)}, the services ignore {sorted(ignored)} plus core")
if VERBOSE and k8s.returncode == 0:
    note("kubernetes", "deploy/k8s and the Helm chart data are current; the chart resolves modules like the services")

# --------------------------------------------------------------------------- report
for n in notes:
    print("  ok  ", n)
for e in errors:
    print("  FAIL", e)
print(f"{len(resources)} resources · {len(errors)} problem(s)")
sys.exit(1 if errors else 0)
