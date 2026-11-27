# Requirements (ingested)

Source: docs/superpowers/specs/2026-11-27-jellyfin-12.4-design.md (SPEC)

## Goals

- Build against `net10.0` and `Jellyfin.Controller` / `Jellyfin.Model` 12.4.0.
- Advertise one catalog entry with `targetAbi` `12.4.0.0` and a plugin version newer than `2025.05.17`.
- Keep the plugin GUID `1d5fffc2-1028-4553-9660-bd4966899e44` so an existing install can update.
- CI and `package.py` use the .NET 10 / `net10.0` output.
- Dev compose runs Jellyfin 12.4 and mounts the new DLL.

## Non-goals

- Supporting Jellyfin 10.10 or 10.11.
- Moving onto the official plugin template.
- Changing r18.dev, AsianScreens, or Warashi scraping.
- Replacing the `System.Drawing` cover crop unless the 12.4 build or a cover fetch fails.
- Fixing stale live-HTTP assertions in `Tests/R18ClientTest.cs` beyond what the compiler requires.
- Renaming the plugin or fixing the `Jellfin JAV` display name.

## Anti-goals

- A second binary or a second manifest for older servers.
- Bundling Jellyfin assemblies inside the plugin zip.

## Proof of done

- Successful `dotnet build` of the plugin.
- `dotnet test` compile in `Tests/`.
- Live test failures caused by r18.dev drift are out of scope unless they are compile errors.