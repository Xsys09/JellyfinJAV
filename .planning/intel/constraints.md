# Constraints (ingested)

Source: docs/superpowers/specs/2026-11-27-jellyfin-12.4-design.md (SPEC)

- One binary cannot serve both .NET 8 / Jellyfin 10.10 and .NET 10 / Jellyfin 12.
- `targetAbi` is a minimum; `12.4.0.0` is correct for a 12.4-only catalog.
- The version string must increase: a server that already has `2025.05.17` skips a download of the same version and keeps the old DLL.
- Jellyfin package references must set `ExcludeAssets=runtime` so the host supplies those assemblies.
- Jellyfin 12 runs on .NET 10, so the 10.10.7 binary cannot load there.
- Repo is for Jellyfin 12.4 server only (no 10.10/10.11 support).