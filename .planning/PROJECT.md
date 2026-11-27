# JellyfinJAV

## What This Is

JellyfinJAV is a Jellyfin metadata plugin that scrapes and serves Japanese adult video (JAV) metadata and cover images for movies and person records, via providers for R18, Asianscreens, and Warashi. This repository is retargeted to Jellyfin 12.4 on .NET 10 only; it does not support Jellyfin 10.10/10.11.

## Core Value

The plugin loads and serves JAV metadata on a Jellyfin 12.4 server.

## Requirements

### Validated

- ✓ R18 movie metadata provider (r18.dev JSON → Movie) — existing
- ✓ R18 image/cover provider with DMM cover probing and front-cover crop — existing
- ✓ Asianscreens person metadata and image provider — existing
- ✓ Warashi person metadata and image provider — existing
- ✓ Plugin configuration page (actress name order, video display name) — existing
- ✓ Live-network NUnit tests over R18Client — existing

### Active

- [ ] Build against `net10.0` and `Jellyfin.Controller` / `Jellyfin.Model` 12.4.0 (RET-01)
- [ ] Plugin version `2026.11.27` in `AssemblyVersion`/`FileVersion`, newer than `2025.05.17` (RET-02)
- [ ] Jellyfin package references set `ExcludeAssets=runtime` so the host supplies assemblies (RET-03)
- [ ] manifest.json advertises one catalog entry with `targetAbi` `12.4.0.0` (MAN-01, MAN-02)
- [ ] Plugin GUID `1d5fffc2-1028-4553-9660-bd4966899e44` preserved (MAN-03)
- [ ] package.py rewrites the single manifest version in place (PKG-01)
- [ ] CI uses .NET 10 SDK and runs `dotnet test` in `Tests/` (PKG-02)
- [ ] Dev compose runs Jellyfin 12.4 and mounts the new DLL (CMP-01)
- [ ] README documents .NET 10 / Jellyfin 12.4 and 12.4-only install (DOC-01)

### Out of Scope

- Supporting Jellyfin 10.10 or 10.11 — one binary cannot serve both .NET 8 and .NET 10
- Moving onto the official plugin template — more movement, same runtime result
- Changing r18.dev, AsianScreens, or Warashi scraping — no scraper/provider rewrite
- Replacing the `System.Drawing` cover crop unless the 12.4 build or a cover fetch fails
- Fixing stale live-HTTP assertions in `Tests/R18ClientTest.cs` beyond what the compiler requires
- Renaming the plugin or fixing the `Jellfin JAV` display name
- A second binary or second manifest for older servers — anti-goal
- Bundling Jellyfin assemblies inside the plugin zip — anti-goal

## Context

- Jellyfin metadata plugin (class library, no `Main`); providers discovered by host reflection.
- Target framework `net10.0` in `JellyfinJav/JellyfinJav.csproj` and `Tests/Tests.csproj`, matched to Jellyfin 12.x on .NET 10.
- Central package management via `Directory.Packages.props` (Jellyfin 12.0.0, AngleSharp 0.25.0, System.Drawing.Common 10.0.0, NUnit 4.2.2).
- Known compile-integrity issues to resolve during retarget: empty `Api/AsianscreensClient.cs` referenced by person providers; `config_page.html` not registered as EmbeddedResource; missing `AssemblyVersion`/`FileVersion` properties that `package.py` reads.
- Dev machine has only .NET 6 SDK installed; .NET 10 SDK required to build.
- Known documentation drift: README requires .NET 5, CI installs 5.0.x, compose mounts `net50` + AngleSharp 0.14.0, CLAUDE.md says net80/10.10.7.

## Constraints

- **Tech stack**: .NET 10 / `net10.0` only; Jellyfin 12.x server on .NET 10
- **Compatibility**: `targetAbi` `12.4.0.0` is a minimum; plugin cannot serve .NET 8 / Jellyfin 10.10
- **Versioning**: version string must increase (`2025.05.17` → `2026.11.27`); servers skip equal/lower versions
- **Dependencies**: Jellyfin packages must set `ExcludeAssets=runtime` so the host supplies assemblies (never bundle Jellyfin assemblies)
- **Packaging**: `package.py` reads `./PropertyGroup/AssemblyVersion`; manifest has one version row
- **Dev environment**: .NET 10 SDK required to build; Linux hosts need `libgdiplus` for `System.Drawing.Common`

## Key Decisions

| Decision | Rationale | Outcome |
|----------|-----------|---------|
| In-place retarget (bump csproj/manifest/pack/CI/compose; fix compile errors only) | Smallest diff; chosen over new template project and multi-target | — Pending |
| `targetAbi` `12.4.0.0` | Correct minimum for a 12.4-only catalog | — Pending |
| Manifest: one version row; drop 10.x history | Single build target | — Pending |
| Plugin GUID `1d5fffc2-1028-4553-9660-bd4966899e44` unchanged | Existing installs can update | — Pending |
| Scrapers, config page, cover crop stay | No scraper/provider rewrite | — Pending |
| Plugin version `2026.11.27` | Matches existing date-like scheme; increases over `2025.05.17` | — Pending |
| package.py rewrites single manifest version in place | Avoids stacking older rows | — Pending |
| Compose image `jellyfin/jellyfin:12.4`, mount DLL + AngleSharp 1.1.2, port `127.0.0.1:8896` | Matches 12.4 dev target | — Pending |
| CI: `actions/setup-dotnet` .NET 10 SDK, `dotnet test` in `Tests/` | .NET 5 SDK cannot build net10.0 | — Pending |
| Leave unused `FlareSolverrSharp` and excluded `Providers/Javtrailers` unless they break the build | Per spec; smallest diff | — Pending |
| If `System.Drawing` fails to compile on `net10.0`, stop and report (no library swap) | Spec guardrail | — Pending |

## Evolution

This document evolves at phase transitions and milestone boundaries.

**After each phase transition** (via `/gsd-transition`):
1. Requirements invalidated? → Move to Out of Scope with reason
2. Requirements validated? → Move to Validated with phase reference
3. New requirements emerged? → Add to Active
4. Decisions to log? → Add to Key Decisions
5. "What This Is" still accurate? → Update if drifted

**After each milestone** (via `/gsd-complete-milestone`):
1. Full review of all sections
2. Core Value check — still the right priority?
3. Audit Out of Scope — reasons still valid?
4. Update Context with current state

---

*Last updated: 2026-11-27 after ingest-docs bootstrap*