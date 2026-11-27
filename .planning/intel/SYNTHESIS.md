# Synthesis (ingested)

Entry point for downstream planning. Consolidated from 1 classified document.

## Documents

- docs/superpowers/specs/2026-11-27-jellyfin-12.4-design.md — SPEC (medium confidence) — "Jellyfin 12.4 retarget"

## Project summary

Retarget the Jellyfin JAV metadata plugin to Jellyfin 12.4 on .NET 10. Small change: retarget and packaging only; no scraper or provider rewrite. Repo becomes 12.4-only.

## Locked decisions

See decisions.md. Highlights: in-place retarget; targetAbi 12.4.0.0; one manifest version row (drop 10.x history); GUID unchanged; version 2026.11.27; package.py rewrites version in place; compose jellyfin/jellyfin:12.4 on 127.0.0.1:8896; CI .NET 10 SDK; keep scrapers/cover crop.

## Requirements

See requirements.md. Goals: net10.0 + Jellyfin 12.4.0 packages; one catalog entry targetAbi 12.4.0.0 with version > 2025.05.17; keep GUID; CI/package.py .NET 10; dev compose 12.4 + DLL mount. Non-goals and anti-goals enumerated. Proof of done: dotnet build + dotnet test compile.

## Constraints

See constraints.md. Key: single binary can't serve .NET 8 and .NET 10; targetAbi minimum; version must increase; ExcludeAssets=runtime on Jellyfin packages; 12.4 server only.

## Context

See context.md. Cross-references: manifest.json, package.py, Tests/R18ClientTest.cs, README, Providers/Javtrailers, FlareSolverrSharp.

## Conflicts

None. See INGEST-CONFLICTS.md (0 blockers, 0 warnings, 0 info). Single document, no existing planning context to contradict.