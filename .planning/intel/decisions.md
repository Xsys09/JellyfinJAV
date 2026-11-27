# Decisions (ingested)

Source: docs/superpowers/specs/2026-11-27-jellyfin-12.4-design.md (SPEC, precedence SPEC)

## Locked decisions

- **In-place retarget.** Bump the existing csproj, manifest, pack script, CI, and compose file; fix compile errors only. Rejected alternatives: new project from the official plugin template (same providers, new layout — more movement, same runtime result); multi-target 10.10 and 12.4 (rejected; repo is 12.4-only). Rationale: smallest diff.
- **targetAbi:** `12.4.0.0`. One catalog entry, `targetAbi` minimum 12.4.0.0.
- **Manifest:** one version row for this build. Drop the 10.x history from `manifest.json`.
- **Plugin GUID:** `1d5fffc2-1028-4553-9660-bd4966899e44` (unchanged, so an existing install can update).
- **Scrapers, config page, and cover crop:** stay as-is.
- **Plugin version:** `2026.11.27` in `AssemblyVersion` and `FileVersion`, matching the existing date-like scheme.
- **package.py:** rewrites the single manifest version in place instead of stacking older rows.
- **Dev compose:** image `jellyfin/jellyfin:12.4`; mount `JellyfinJav/bin/Debug/net10.0/JellyfinJav.dll` and AngleSharp 1.1.2 from the NuGet cache; host port `127.0.0.1:8896`.
- **CI:** `actions/setup-dotnet` with the .NET 10 SDK; still `dotnet test` in `Tests/`.
- **Unused references:** leave `FlareSolverrSharp` and the excluded `Providers/Javtrailers` tree unless they break the build.
- **README:** development section states .NET 10 and Jellyfin 12.4; install instructions point at this repo's manifest for 12.4 only.

## Explicit non-decisions (left to builder)

- Signature/namespace changes the 12.4 packages require in existing providers; behavior stays the same.
- If `System.Drawing` fails to compile on `net10.0`, stop and report; do not swap image libraries.