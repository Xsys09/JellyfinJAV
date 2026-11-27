# Requirements: JellyfinJAV

**Defined:** 2026-11-27
**Core Value:** The plugin loads and serves JAV metadata on a Jellyfin 12.4 server.

## v1 Requirements

### Retarget (Build)

- [ ] **RET-01**: Build against `net10.0` and `Jellyfin.Controller` / `Jellyfin.Model` 12.4.0
- [ ] **RET-02**: `AssemblyVersion` and `FileVersion` set to `2026.11.27` (newer than `2025.05.17`)
- [ ] **RET-03**: Jellyfin package references set `ExcludeAssets=runtime` so the host supplies assemblies

### Manifest

- [ ] **MAN-01**: manifest.json advertises one catalog entry with `targetAbi` `12.4.0.0`
- [ ] **MAN-02**: manifest.json contains a single version row for this build (10.x history dropped)
- [ ] **MAN-03**: Plugin GUID remains `1d5fffc2-1028-4553-9660-bd4966899e44`

### Packaging

- [ ] **PKG-01**: package.py rewrites the single manifest version in place
- [ ] **PKG-02**: CI uses `actions/setup-dotnet` with the .NET 10 SDK and runs `dotnet test` in `Tests/`

### Compose

- [ ] **CMP-01**: Dev compose runs `jellyfin/jellyfin:12.4` and mounts the new DLL (plus AngleSharp 1.1.2), host port `127.0.0.1:8896`

### Documentation

- [ ] **DOC-01**: README development section states .NET 10 and Jellyfin 12.4; install instructions point at this repo's manifest for 12.4 only

## v2 Requirements

(none — retarget is a single milestone)

## Out of Scope

| Feature | Reason |
|---------|--------|
| Jellyfin 10.10 / 10.11 support | One binary cannot serve both .NET 8 and .NET 10 |
| Moving onto the official plugin template | More movement, same runtime result |
| r18.dev / AsianScreens / Warashi scraping changes | No scraper or provider rewrite |
| Replacing `System.Drawing` cover crop | Unless the 12.4 build or a cover fetch fails |
| Stale live-HTTP assertions in `Tests/R18ClientTest.cs` | Out of scope unless compile errors |
| Renaming plugin / fixing `Jellfin JAV` display name | Not part of retarget |
| Second binary or second manifest for older servers | Anti-goal |
| Bundling Jellyfin assemblies in the plugin zip | Anti-goal |

## Traceability

| Requirement | Phase | Status |
|-------------|-------|--------|
| RET-01 | Phase 1 | Pending |
| RET-02 | Phase 1 | Pending |
| RET-03 | Phase 1 | Pending |
| MAN-01 | Phase 1 | Pending |
| MAN-02 | Phase 1 | Pending |
| MAN-03 | Phase 1 | Pending |
| PKG-01 | Phase 1 | Pending |
| PKG-02 | Phase 1 | Pending |
| CMP-01 | Phase 1 | Pending |
| DOC-01 | Phase 1 | Pending |

**Coverage:**
- v1 requirements: 10 total
- Mapped to phases: 10
- Unmapped: 0 ✓

---

*Requirements defined: 2026-11-27*
*Last updated: 2026-11-27 after ingest-docs bootstrap*