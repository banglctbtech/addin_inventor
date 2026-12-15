#!/usr/bin/env python3
"""Static checks for KickstartInventor.iss (not a substitute for ISCC)."""
from __future__ import annotations

import re
import sys
from pathlib import Path

ISS = Path(__file__).with_name("KickstartInventor.iss")


def section(text: str, name: str) -> str:
    m = re.search(rf"^\[{re.escape(name)}\]\s*\n(.*?)(?=^\[|\Z)", text, re.M | re.S)
    if not m:
        raise SystemExit(f"Missing [{name}] section")
    return m.group(1)


def setup_value(setup: str, key: str) -> str:
    m = re.search(rf"^{re.escape(key)}\s*=\s*(.+)$", setup, re.M)
    if not m:
        raise SystemExit(f"[Setup] missing {key}=")
    return m.group(1).strip()


def main() -> int:
    text = ISS.read_text(encoding="utf-8")
    errors: list[str] = []

    setup = section(text, "Setup")
    langs = section(text, "Languages")
    files = section(text, "Files")
    uninstall = section(text, "UninstallDelete")
    code = section(text, "Code")
    custom = section(text, "CustomMessages")

    default_dir = setup_value(setup, "DefaultDirName")
    if r"{commonappdata}\Autodesk\ApplicationPlugins" not in default_dir:
        errors.append(f"DefaultDirName should be %ProgramData% ApplicationPlugins, got: {default_dir}")

    output = setup_value(setup, "OutputBaseFilename")
    if output != "InventorAddin-Setup":
        errors.append(f"OutputBaseFilename expected InventorAddin-Setup, got {output}")

    if setup_value(setup, "PrivilegesRequired").lower() != "admin":
        errors.append("PrivilegesRequired should be admin")

    if "Vietnamese.isl" not in langs:
        errors.append("[Languages] must use Vietnamese.isl")
    if "Name: \"vietnamese\"" not in langs and 'Name: "vietnamese"' not in langs:
        errors.append("[Languages] Name should be vietnamese")

    if "{#StagingDir}" not in files:
        errors.append("[Files] should copy from {#StagingDir}")

    if "{app}" not in uninstall:
        errors.append("[UninstallDelete] should remove {app}")

    if "Inventor2026Found" not in code:
        errors.append("[Code] missing Inventor 2026 detection")
    if "DotNet8DesktopInstalled" not in code:
        errors.append("[Code] missing .NET 8 Desktop Runtime check")

    for key in ("InventorMissing", "DotNetMissing", "FinishedHint"):
        if f".{key}=" not in custom.replace(" ", ""):
            if not re.search(rf"\.{key}\s*=", custom):
                errors.append(f"[CustomMessages] missing {key}")

    if errors:
        print("ISS static check FAILED:")
        for e in errors:
            print(" -", e)
        return 1

    print(f"OK: {ISS.name} has required Inno Setup sections, VN language,")
    print("    ApplicationPlugins default dir, Inventor/.NET checks, uninstall cleanup.")
    print("NOTE: This is not ISCC compilation. Compile on Windows with Build-Installer.ps1.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
