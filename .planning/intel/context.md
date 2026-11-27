# Context (ingested)

Source: docs/superpowers/specs/2026-11-27-jellyfin-12.4-design.md (SPEC)

## Project

JellyfinJAV — a Jellyfin plugin serving JAV metadata (scrapers r18.dev, AsianScreens, Warashi). This repo is retargeted to Jellyfin 12.4 on .NET 10 only. Size: small change — retarget and packaging, no scraper or provider rewrite.

## Intent

Make this plugin load and serve metadata on a Jellyfin 12.4 server. Jellyfin 12 runs on .NET 10, so the 10.10.7 binary cannot load there.

## Scope notes

- Cross-references touched: `manifest.json`, `package.py`, `Tests/R18ClientTest.cs`, `README`, `Providers/Javtrailers`, `FlareSolverrSharp`.
- Approach chosen: stay in this project; bump existing csproj/manifest/pack script/CI/compose; fix compile errors only. Rejected: new project from template; multi-target 10.10 + 12.4.