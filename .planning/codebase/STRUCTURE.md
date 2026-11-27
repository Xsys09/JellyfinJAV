---
last_mapped_commit: 127e42a7db96addaecc07ced5e91c0a2d83afe59
last_mapped_at: 2026-11-27
---
# Codebase Structure

**Analysis Date:** 2026-11-27

## Directory Layout

```text
JellyfinJAV/
├── JellyfinJav/                 # Plugin source (assembly: JellyfinJav)
│   ├── Api/                     # Scraper clients + domain models
│   │   ├── R18Client.cs         # r18.dev JSON scraper
│   │   ├── WarashiClient.cs     # warashi-asian-pornstars.fr HTML scraper
│   │   ├── AsianscreensClient.cs# 0-byte file; type referenced but missing
│   │   ├── Video.cs             # readonly struct (video domain model)
│   │   ├── Actress.cs           # readonly struct (person domain model)
│   │   ├── VideoResult.cs       # mutable struct (search hit)
│   │   └── ActressResult.cs     # mutable struct (search hit)
│   ├── Providers/               # Jellyfin provider adapters
│   │   ├── Utility.cs           # shared helper (filename, display name, crop)
│   │   ├── R18/                 # Movie provider family
│   │   │   ├── R18Provider.cs
│   │   │   ├── R18ImageProvider.cs
│   │   │   └── R18ExternalId.cs
│   │   ├── Asianscreens/        # Person provider family
│   │   │   ├── AsianscreensPersonProvider.cs
│   │   │   ├── AsianscreensPersonImageProvider.cs
│   │   │   └── AsianscreensExternalId.cs
│   │   └── Warashi/             # Person provider family
│   │       ├── WarashiPersonProvider.cs
│   │       ├── WarashiPersonImageProvider.cs
│   │       └── WarashiExternalId.cs
│   ├── Plugin.cs                # BasePlugin + IHasWebPages entry
│   ├── PluginConfiguration.cs   # persisted options + enums
│   ├── Extensions.cs            # string Trim/TrimStart/TrimEnd helpers
│   ├── config_page.html         # dashboard configuration UI
│   ├── JellyfinJav.csproj       # plugin project (net10.0)
│   ├── bin/                     # build output (ignored, present locally)
│   └── obj/                     # build intermediates (ignored, present locally)
├── Tests/                       # NUnit test project (net10.0)
│   ├── R18ClientTest.cs         # live-network tests against R18Client
│   └── Tests.csproj             # references JellyfinJav project
├── docs/
│   └── superpowers/specs/
│       └── 2026-11-27-jellyfin-12.4-design.md  # retarget design note
├── release/                     # packaging output (ignored)
│   └── 2025.05.17/meta.json     # last generated catalog entry
├── screenshots/                 # README images
├── .github/
│   ├── workflows/dotnetcore.yml # CI: restore+test on master
│   └── prompts/                 # vendored agent/design skill content
├── .planning/codebase/          # GSD codebase map (this document)
├── .claude/ .cursor/ .continue/ .gemini/ .opencode/  # agent/tool config (not app code)
├── .gitnexus/                   # code-intelligence index + runner
├── Directory.Packages.props     # central NuGet versions
├── JellyfinJav.sln              # solution: JellyfinJav + Tests
├── manifest.json                # Jellyfin plugin catalog
├── package.py                   # release zip + manifest updater
├── build.sh                     # build + docker-compose dev loop
├── docker-compose.yml           # local Jellyfin dev container
├── .editorconfig                # single SA1512 suppression
├── README.md                    # install/usage/dev instructions
├── CLAUDE.md / AGENTS.md        # agent instructions + GitNexus notes
└── progress.md                  # refactor progress notes
```

## Directory Purposes

**`JellyfinJav/`:**
- Purpose: The shipped plugin assembly. Everything here is compiled into `JellyfinJav.dll`.
- Contains: Plugin shell, provider adapters, scraper clients, domain models, config page.
- Key files: `JellyfinJav/Plugin.cs`, `JellyfinJav/PluginConfiguration.cs`, `JellyfinJav/JellyfinJav.csproj`.

**`JellyfinJav/Api/`:**
- Purpose: Site-specific scraping and transport-neutral domain types. This folder must not reference Jellyfin model types (it currently imports `MediaBrowser.Controller.Entities` only in `R18Client.cs`, which is unnecessary).
- Contains: `*Client.cs` scrapers and `Video`/`Actress`/`*Result` structs.
- Key files: `JellyfinJav/Api/R18Client.cs` (192 lines), `JellyfinJav/Api/WarashiClient.cs` (152 lines), `JellyfinJav/Api/Video.cs`, `JellyfinJav/Api/Actress.cs`.

**`JellyfinJav/Providers/`:**
- Purpose: Jellyfin provider implementations and shared provider utility.
- Contains: One subfolder per provider family, plus `Utility.cs` at the root.
- Key files: `JellyfinJav/Providers/Utility.cs`, `JellyfinJav/Providers/R18/R18Provider.cs`.

**`JellyfinJav/Providers/R18/`:**
- Purpose: Movie metadata, movie cover art, and R18 external id.
- Contains: `R18Provider.cs` (150 lines), `R18ImageProvider.cs` (110 lines), `R18ExternalId.cs`.
- Key files: `JellyfinJav/Providers/R18/R18Provider.cs`.

**`JellyfinJav/Providers/Asianscreens/`:**
- Purpose: Person metadata/images for asianscreens.com.
- Contains: `AsianscreensPersonProvider.cs`, `AsianscreensPersonImageProvider.cs`, `AsianscreensExternalId.cs`.
- Key files: `JellyfinJav/Providers/Asianscreens/AsianscreensPersonProvider.cs` (depends on the missing `Api.AsianscreensClient`).

**`JellyfinJav/Providers/Warashi/`:**
- Purpose: Person metadata/images for warashi-asian-pornstars.fr.
- Contains: `WarashiPersonProvider.cs`, `WarashiPersonImageProvider.cs`, `WarashiExternalId.cs`.
- Key files: `JellyfinJav/Providers/Warashi/WarashiPersonProvider.cs`.

**`Tests/`:**
- Purpose: NUnit test project, compiled separately and linked by `ProjectReference`.
- Contains: `R18ClientTest.cs` only; tests hit live r18.dev.
- Key files: `Tests/R18ClientTest.cs`, `Tests/Tests.csproj`.

**`docs/`:**
- Purpose: Design/decision notes. Currently one spec.
- Contains: `docs/superpowers/specs/2026-11-27-jellyfin-12.4-design.md` (net10.0 / Jellyfin 12.4 retarget intent).
- Key files: `docs/superpowers/specs/2026-11-27-jellyfin-12.4-design.md`.

**`release/`:**
- Purpose: Packaging staging and output. Ignored by `.gitignore` (`release/`).
- Contains: `release/<version>/meta.json` and generated zips. Only `release/2025.05.17/meta.json` exists locally.

**`screenshots/`:**
- Purpose: Images referenced by `README.md` (`example-grid.jpg`, `example-video.jpg`, `example-actress.jpg`).

**`.github/`:**
- Purpose: CI and vendored agent prompt/skill content.
- Contains: `workflows/dotnetcore.yml` (build/test on `master`), `copilot-instructions.md`, `prompts/**`.
- Key files: `.github/workflows/dotnetcore.yml`.

**`.planning/codebase/`:**
- Purpose: GSD codebase map consumed by plan/execute phases.
- Contains: `ARCHITECTURE.md`, `STRUCTURE.md`, and other mapper outputs.

**Agent/tooling directories (not application code):**
- `.claude/`, `.cursor/`, `.continue/`, `.gemini/`, `.opencode/` — per-tool skill/config trees.
- `.gitnexus/` — code-intelligence index (`gitnexus.json`, `run.cjs`, caches).
- `.remember/`, `.ruv-swarm/`, `.cmem-projects/`, `agent-transcripts/`, `.vs/` — local tool state.

## Key File Locations

**Entry Points:**
- `JellyfinJav/Plugin.cs`: Plugin class, GUID, name, config page registration, `Plugin.Instance`.
- `JellyfinJav/Providers/R18/R18Provider.cs`: Movie metadata/search/image-response entry.
- `JellyfinJav/Providers/Warashi/WarashiPersonProvider.cs`: Person metadata/search entry.
- `JellyfinJav/Providers/Asianscreens/AsianscreensPersonProvider.cs`: Person metadata/search entry (blocked by missing client type).
- `JellyfinJav/Api/R18Client.cs`: Scraper entry used directly by tests.

**Configuration:**
- `JellyfinJav/PluginConfiguration.cs`: Persisted plugin options (`ActressNameOrder`, `VideoDisplayName`, `EnableActresses`).
- `JellyfinJav/config_page.html`: Dashboard UI for those options.
- `JellyfinJav/JellyfinJav.csproj`: Target framework, package references, (missing) embedded resource declaration.
- `Tests/Tests.csproj`: Test target framework and analyzer references.
- `Directory.Packages.props`: All NuGet versions (central package management).
- `.editorconfig`: `SA1512` disabled for `*.cs`.
- `docker-compose.yml`: Local Jellyfin container and plugin DLL mount.
- `.github/workflows/dotnetcore.yml`: CI restore/test.

**Core Logic:**
- `JellyfinJav/Providers/Utility.cs`: JAV code extraction, display-name rules, cover crop.
- `JellyfinJav/Api/R18Client.cs`: r18.dev search/load and title/actress normalization.
- `JellyfinJav/Api/WarashiClient.cs`: HTML search/profile parsing for actresses.
- `JellyfinJav/Api/Video.cs`, `JellyfinJav/Api/Actress.cs`: Domain models and equality.

**Testing:**
- `Tests/R18ClientTest.cs`: All current tests (7 `[Test]` methods, live network).

**Release/Packaging:**
- `package.py`: Builds Release, copies DLL + AngleSharp, zips into `release/`, updates `manifest.json`.
- `manifest.json`: Jellyfin catalog with GUID `1d5fffc2-1028-4553-9660-bd4966899e44`.
- `build.sh`: `dotnet build` then `docker-compose up -d`.

## Naming Conventions

**Files:**
- C# files are PascalCase and match the primary type: `R18Provider.cs`, `WarashiClient.cs`, `PluginConfiguration.cs`.
- Scraper clients end in `Client`: `R18Client.cs`, `WarashiClient.cs`, `AsianscreensClient.cs`.
- Metadata providers end in `Provider`; image providers end in `ImageProvider`; external ids end in `ExternalId`: `R18Provider.cs`, `R18ImageProvider.cs`, `R18ExternalId.cs`, `WarashiPersonProvider.cs`.
- Test files end in `Test.cs`: `Tests/R18ClientTest.cs` (not `*.spec.*`, not `*Tests.cs`).
- HTML/script config files are snake_case: `config_page.html`.
- Python tooling is lowercase: `package.py`.
- Markdown docs are UPPERCASE at the root (`README.md`, `CLAUDE.md`, `AGENTS.md`) and kebab-case under `docs/`.

**Directories:**
- Provider families use the site's display name in PascalCase: `Providers/R18/`, `Providers/Asianscreens/`, `Providers/Warashi/`.
- Scraper/domain code lives in `Api/` (singular, capitalized).

**Namespaces (do not assume folder == namespace):**
- Root namespace: `JellyfinJav` (`JellyfinJav/Plugin.cs`, `PluginConfiguration.cs`, `Extensions.cs`).
- `JellyfinJav.Api` for everything in `Api/` (`JellyfinJav/Api/R18Client.cs`).
- `JellyfinJav.Providers` for `Providers/Utility.cs`.
- Provider families append `Provider` to the namespace: `JellyfinJav.Providers.R18Provider`, `JellyfinJav.Providers.AsianscreensProvider`, `JellyfinJav.Providers.WarashiProvider`. Follow this pattern when adding a family, even though the folder is just `R18/`.

**Types and members:**
- Types PascalCase; private static fields PascalCase in this codebase (`HttpClient`, `Context`, `Client`), not `_camelCase`.
- Interfaces implemented are Jellyfin's; no project-local interfaces exist.
- Provider keys are exact-case strings: `"R18"`, `"Asianscreens"`, `"Warashi"`.

## Where to Add New Code

**New Provider Family (e.g. a new site):**
- Primary code: create `JellyfinJav/Providers/<SiteName>/` containing `<SiteName>Provider.cs` (or `<SiteName>PersonProvider.cs`), `<SiteName>ImageProvider.cs`, `<SiteName>ExternalId.cs`.
- Namespace: `JellyfinJav.Providers.<SiteName>Provider` (match the existing suffix convention).
- Scraper: add `JellyfinJav/Api/<SiteName>Client.cs` returning `JellyfinJav.Api.Video` or `JellyfinJav.Api.Actress`.
- Register the embedded config page resource in `JellyfinJav/JellyfinJav.csproj` if the provider needs UI; otherwise no registration is needed — Jellyfin discovers providers by reflection.
- Tests: `Tests/<SiteName>ClientTest.cs`.

**New Movie Metadata Source:**
- Implement `IRemoteMetadataProvider<Movie, MovieInfo>` (+ `IHasOrder`) under `JellyfinJav/Providers/<SiteName>/`, mirroring `JellyfinJav/Providers/R18/R18Provider.cs`.
- Reuse `Utility.GetVideoOriginalTitle`, `Utility.ExtractCodeFromFilename`, and `Utility.CreateVideoDisplayName` rather than re-implementing filename/display rules.
- Add the matching `IExternalId` with `ExternalIdMediaType.Movie` and a real `UrlFormatString`.

**New Person Metadata Source:**
- Implement `IRemoteMetadataProvider<Person, PersonLookupInfo>` and `IRemoteImageProvider` under `JellyfinJav/Providers/<SiteName>/`.
- Reuse the person mapping shape from `JellyfinJav/Providers/Warashi/WarashiPersonProvider.cs` (birthdate → `PremiereDate`, birthplace → `ProductionLocations`, `Overview = "\u200B"`).
- Add `IExternalId` with `ExternalIdMediaType.Person`.

**New Scraper / Parser:**
- Implementation: `JellyfinJav/Api/<SiteName>Client.cs`. Keep it free of Jellyfin model types; return `Video`/`Actress` (or a new struct in `Api/`).
- Parse HTML with AngleSharp (`BrowsingContext.New()` + `QuerySelector`) as in `JellyfinJav/Api/WarashiClient.cs`, or JSON with Newtonsoft `JObject` as in `JellyfinJav/Api/R18Client.cs`.
- Put normalization helpers as `private static` methods in the same client (`NormalizeName`, `NormalizeTitle`, `ExtractId`).

**New Configuration Option:**
- Add a property to `JellyfinJav/PluginConfiguration.cs` with XML docs.
- Add the control and JS binding in `JellyfinJav/config_page.html` (`pageshow` read + `submit` write blocks).
- Ensure `config_page.html` is declared as an `EmbeddedResource` in `JellyfinJav/JellyfinJav.csproj` — the current project omits it.
- Consume the option via `Plugin.Instance?.Configuration` (see `JellyfinJav/Providers/Utility.cs:66`).

**Utilities:**
- Shared provider helpers: `JellyfinJav/Providers/Utility.cs` (static class).
- String helpers: `JellyfinJav/Extensions.cs` (extension methods on `string`).
- Do not add helpers to `Plugin.cs`; keep it limited to plugin identity and page registration.

**Tests:**
- Location: `Tests/<Subject>Test.cs`, namespace `Tests`, NUnit `[Test]` attributes, `Assert.That` constraints.
- Test project references the plugin via `..\JellyfinJav\JellyfinJav.csproj`; no mocks exist today.

## Special Directories

**`JellyfinJav/bin/` and `JellyfinJav/obj/`:**
- Purpose: Build output and intermediates.
- Generated: Yes.
- Committed: No (`.gitignore` ignores `bin/`, `obj/`), but present locally with `net10.0` and stale `net60` folders.

**`Tests/bin/` and `Tests/obj/`:**
- Purpose: Test build output and intermediates.
- Generated: Yes.
- Committed: No.

**`release/`:**
- Purpose: `package.py` staging, generated zips, and catalog metadata.
- Generated: Yes.
- Committed: No (ignored), though a local `release/2025.05.17/meta.json` exists.

**`.planning/codebase/`:**
- Purpose: GSD mapper output consumed by planning/execution phases.
- Generated: Yes (by mapper agents).
- Committed: Typically yes as planning state.

**`.gitnexus/`:**
- Purpose: Local code-intelligence index (SQLite-ish `lbug`, `meta.json`, `run.cjs`, parse caches).
- Generated: Yes.
- Committed: Only `.gitignore`, `gitnexus.json`, `run.cjs` style config are intended to be tracked; caches are not.

**`.github/prompts/`:**
- Purpose: Vendored skill/prompt content (design, slides, ui-styling, ui-ux-pro-max). Not used by the .NET build.
- Generated: No (checked in).
- Committed: Yes.

**Agent tool directories (`.claude/`, `.cursor/`, `.continue/`, `.gemini/`, `.opencode/`, `.remember/`, `.ruv-swarm/`, `.cmem-projects/`, `agent-transcripts/`, `.vs/`):**
- Purpose: Local agent/tool configuration and state; no runtime effect on the plugin.
- Generated: Mostly yes.
- Committed: Mixed; many are untracked per `git status`.

---

*Structure analysis: 2026-11-27*
