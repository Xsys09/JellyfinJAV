# Roadmap: JellyfinJAV

## Overview

Retarget the Jellyfin JAV metadata plugin from Jellyfin 10.10.7 / .NET 8 to Jellyfin 12.4 / .NET 10: bump the build, manifest, packaging, CI, and dev compose; fix compile errors only; verify the plugin builds and tests compile. No scraper or provider rewrite.

## Phases

**Phase Numbering:**
- Integer phases (1, 2, 3): Planned milestone work
- Decimal phases (2.1, 2.2): Urgent insertions (marked with INSERTED)

- [ ] **Phase 1: Retarget to Jellyfin 12.4 (.NET 10)** - Build, manifest, packaging, CI, and compose retargeted; compile verified

## Phase Details

### Phase 1: Retarget to Jellyfin 12.4 (.NET 10)
**Goal**: The plugin builds against `net10.0` with Jellyfin 12.4.0 packages, advertises a 12.4-only catalog entry, packages and CI use .NET 10, and dev compose runs Jellyfin 12.4.
**Depends on**: Nothing (first phase)
**Requirements**: RET-01, RET-02, RET-03, MAN-01, MAN-02, MAN-03, PKG-01, PKG-02, CMP-01, DOC-01
**Success Criteria** (what must be TRUE):
  1. `dotnet build JellyfinJav/JellyfinJav.csproj` succeeds with the .NET 10 SDK.
  2. `dotnet test Tests/Tests.csproj` compiles.
  3. manifest.json advertises one entry with `targetAbi` `12.4.0.0` and version `2026.11.27`.
  4. Dev compose runs `jellyfin/jellyfin:12.4` and mounts the new DLL on host port `127.0.0.1:8896`.
**Plans**: 3 plans

Plans:
- [ ] 01-01: Retarget csproj and package references (net10.0, Jellyfin 12.4.0, ExcludeAssets=runtime; restore EmbeddedResource config_page; add AssemblyVersion/FileVersion)
- [ ] 01-02: Update manifest.json, package.py, CI workflow, docker-compose.yml, and README for .NET 10 / Jellyfin 12.4
- [ ] 01-03: Resolve compile-integrity issues (AsianscreensClient) and verify build + tests compile

## Progress

**Execution Order:**
Phases execute in numeric order: 1

| Phase | Plans Complete | Status | Completed |
|-------|----------------|--------|-----------|
| 1. Retarget to Jellyfin 12.4 (.NET 10) | 0/3 | Not started | - |