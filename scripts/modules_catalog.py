"""The Nexid module catalogue for the deployment scripts (select-modules.py, gen-k8s.py, verify-orchestration.py).

Read from src/SideCar/Common/Nexid.Common.Application/Deployment/ModuleCatalogDeployment.cs, the list the services
use, so the scripts never drift from the code.
"""
from __future__ import annotations

import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
CATALOG = ROOT / "src/SideCar/Common/Nexid.Common.Application/Deployment/ModuleCatalogDeployment.cs"
IGNORED = {"postgres", "sqlserver", "oracle", "mysql"}
CORE_ONLY = "core"
AUTHZ = "authz"
BIOMETRICS = "biometrics"
GROUPS = {AUTHZ: "Authorization", BIOMETRICS: "Biometrics"}


def catalog() -> dict[str, dict]:
    """name → {kind, title, requires}, in catalogue order."""
    code = CATALOG.read_text(encoding="utf-8")
    constants = dict(re.findall(r'const string (\w+) = "([^"]+)";', code))
    arrays = {name: [constants.get(x.strip(), x.strip().strip('"')) for x in body.split(",") if x.strip()]
              for name, body in re.findall(r"string\[\] (\w+) = \[([^\]]*)\];", code)}
    modules: dict[str, dict] = {}
    for name, kind, title, requires in re.findall(
            r'new\((\w+|"[^"]+"), ModuleKindDeployment\.(\w+), "([^"]*)", (\w+|\[[^\]]*\])\)', code):
        name = constants.get(name, name.strip('"'))
        req = arrays[requires] if requires in arrays else [r.strip().strip('"') for r in requires.strip("[]").split(",") if r.strip()]
        modules[name] = {"kind": kind, "title": title, "requires": req}
    if not modules:
        sys.exit(f"No module found in {CATALOG}")
    return modules


def resolve(selection: str, modules: dict[str, dict]) -> set[str] | None:
    """Deployed module names (core included), or None for everything. Same rules as DeployedModulesDeployment.Parse."""
    names = [n.strip().lower() for n in re.split(r"[,; \t\n]+", selection) if n.strip()]
    if not names or "*" in names or "all" in names:
        return None
    names = [n for n in names if n not in IGNORED and n != CORE_ONLY]
    chosen = {n for n, m in modules.items() if m["kind"] == "Core"}

    def add(name: str) -> None:
        if name in chosen:
            return
        chosen.add(name)
        for r in modules[name]["requires"]:
            add(r)

    unknown = []
    for n in names:
        if n in GROUPS:
            for m, d in modules.items():
                if d["kind"] == GROUPS[n]:
                    add(m)
        elif n in modules:
            add(n)
        else:
            unknown.append(n)
    if unknown:
        sys.exit(f"Unknown module(s): {', '.join(unknown)}. Run scripts/select-modules.py --list.")
    return chosen


def value(deployed: set[str] | None, modules: dict[str, dict]) -> str:
    """The Nexid:Modules value: *, the optional modules in catalogue order, or core."""
    if deployed is None:
        return "*"
    return ",".join(n for n, m in modules.items() if n in deployed and m["kind"] != "Core") or CORE_ONLY
