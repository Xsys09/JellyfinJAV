#!/usr/bin/env python
import xml.etree.ElementTree as ET
from datetime import datetime
from pathlib import Path
from hashlib import md5
import json
import os
import re
import subprocess
import shutil
import zipfile

TARGET_FRAMEWORK = "net10.0"
ANGLESHARP_VERSION = "1.1.2"
CHANGELOG = (
    "Add Javdatabase movie metadata provider; route r18.dev through FlareSolverr "
    "(configurable URL) and log Cloudflare blocks; harden R18 JSON parsing."
)


def repo_slug():
    """Return the GitHub owner/repo that hosts this manifest and its releases."""
    env = os.environ.get("GITHUB_REPOSITORY")
    if env:
        return env

    try:
        url = subprocess.check_output(
            ["git", "remote", "get-url", "origin"], text=True).strip()
        match = re.search(r"github\.com[:/](.+?)(?:\.git)?$", url)
        if match:
            return match.group(1)
    except (subprocess.CalledProcessError, FileNotFoundError):
        pass

    return "Kyuhaku/JellyfinJAV"


REPO = repo_slug()

tree = ET.parse("JellyfinJav/JellyfinJav.csproj")
version = tree.find("./PropertyGroup/AssemblyVersion").text

packages = ET.parse("Directory.Packages.props")
controller = packages.find("./ItemGroup/PackageVersion[@Include='Jellyfin.Controller']")
targetAbi = re.sub(r"-w+", "", controller.attrib["Version"])  # Remove trailing release candidate version.
targetAbi = f"{targetAbi}.0"
timestamp = datetime.now().strftime("%Y-%m-%dT%H:%M:%SZ")

meta = {
    "category": "Metadata",
    "guid": "1d5fffc2-1028-4553-9660-bd4966899e44",
    "name": "JellyfinJav",
    "description": "JAV metadata providers for Jellyfin.",
    "owner": "Kyuhaku",
    "overview": "JAV metadata providers for Jellyfin.",
    "targetAbi": targetAbi,
    "timestamp": timestamp,
    "version": version
}

Path(f"release/{version}").mkdir(parents=True, exist_ok=True)
print(json.dumps(meta, indent=4), file=open(f"release/{version}/meta.json", "w"))

subprocess.run([
    "dotnet",
    "build",
    "JellyfinJav/JellyfinJav.csproj",
    "--configuration",
    "Release"
], check=True)

shutil.copy(f"JellyfinJav/bin/Release/{TARGET_FRAMEWORK}/JellyfinJav.dll", f"release/{version}/")
angle_sharp = Path.home() / ".nuget/packages/anglesharp" / ANGLESHARP_VERSION / "lib/netstandard2.0/AngleSharp.dll"
if not angle_sharp.exists():
    raise SystemExit(f"AngleSharp.dll not found at {angle_sharp}; the plugin would fail to load without it")
shutil.copy(angle_sharp, f"release/{version}/")

shutil.make_archive(f"release/jellyfinjav_{version}", "zip", f"release/{version}/")

with zipfile.ZipFile(f"release/jellyfinjav_{version}.zip") as archive:
    packaged = archive.namelist()
if "AngleSharp.dll" not in packaged or "JellyfinJav.dll" not in packaged:
    raise SystemExit(f"Packaged ZIP is incomplete: {packaged}")

entry = {
    "checksum": md5(open(f"release/jellyfinjav_{version}.zip", "rb").read()).hexdigest(),
    "changelog": CHANGELOG,
    "targetAbi": targetAbi,
    "sourceUrl": f"https://github.com/{REPO}/releases/download/{version}/jellyfinjav_{version}.zip",
    "timestamp": timestamp,
    "version": version
}

manifest = json.loads(open("manifest.json", "r").read())

# Keep every previous release in the revision history; only replace an entry
# with the same version so re-running the packaging is idempotent.
versions = [v for v in manifest[0].get("versions", []) if v.get("version") != version]
versions.insert(0, entry)
manifest[0]["versions"] = versions
print(json.dumps(manifest, indent=4), file=open("manifest.json", "w"))
