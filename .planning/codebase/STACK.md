---
last_mapped_commit: 127e42a7db96addaecc07ced5e91c0a2d83afe59
last_mapped_at: 2026-11-27
---
# Technology Stack

**Analysis Date:** 2026-11-27

## Languages

**Primary:**
- C# — all plugin code. Target framework `net10.0` declared in `JellyfinJav/JellyfinJav.csproj` and `Tests/Tests.csproj`. Language version is the SDK default for .NET 10 (C# 14 features available); code uses block-scoped namespaces, `readonly struct`, nullable reference types, and range/index syntax (`source[value.Length..]` in `JellyfinJav/Extensions.cs`).
- HTML + inline JavaScript — plugin configuration UI in `JellyfinJav/config_page.html` (Jellyfin dashboard `emby-*` web components + `ApiClient`).

**Secondary:**
- Python 3 — release packaging script `package.py` (`xml.etree.ElementTree`, `hashlib.md5`, `subprocess`, `shutil`, `json`).
- POSIX shell — `build.sh` (builds then restarts Docker Compose).
- PowerShell — `dotnet-install.ps1` (vendored .NET SDK bootstrap script; not used by the build).
- YAML — CI pipeline `.github/workflows/dotnetcore.yml`.

## Runtime

**Environment:**
- .NET 10 (`net10.0`). This is required by Jellyfin 12.x: `docs/superpowers/specs/2026-11-27-jellyfin-12.4-design.md` states the plugin is retargeted to Jellyfin 12.4 / .NET 10 and that the previous `net80` / Jellyfin 10.10.7 binary cannot load there.
- Host process: Jellyfin server. The plugin is loaded as a library into the Jellyfin process — it has no standalone entry point. `JellyfinJav/Plugin.cs` derives from `MediaBrowser.Common.Plugins.BasePlugin<PluginConfiguration>`.
- `JellyfinJav/obj/Debug/net60/` and `JellyfinJav/obj/Debug/net10.0/` both exist, showing historical target-framework churn; only `net10.0` is current.

**Package Manager:**
- NuGet with **central package management** enabled: `Directory.Packages.props` sets `<ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>` and holds every `<PackageVersion>`.
- Project files use versionless `<PackageReference Include="..." />` (`JellyfinJav/JellyfinJav.csproj`, `Tests/Tests.csproj`).
- Lockfile: **missing** — no `packages.lock.json`, no `global.json`, no `NuGet.config` in the repo. Restore is therefore not reproducible; `JellyfinJav/obj/project.assets.json` and `Tests/obj/project.assets.json` are stale restore artifacts and disagree with the current pins (see "Version drift" below).

## Frameworks

**Core:**
- Jellyfin plugin API — `Jellyfin.Controller` **12.0.0** and `Jellyfin.Model` **12.0.0**, both pinned in `Directory.Packages.props` and referenced with `ExcludeAssets="runtime"` in `JellyfinJav/JellyfinJav.csproj` so the Jellyfin host supplies the assemblies. This is the single most important constraint: the plugin must never bundle Jellyfin assemblies (see `docs/superpowers/specs/2026-11-27-jellyfin-12.4-design.md`).
- Interfaces implemented: `IRemoteMetadataProvider<Movie, MovieInfo>` (`JellyfinJav/Providers/R18/R18Provider.cs`), `IRemoteMetadataProvider<Person, PersonLookupInfo>` (`JellyfinJav/Providers/Asianscreens/AsianscreensPersonProvider.cs`, `JellyfinJav/Providers/Warashi/WarashiPersonProvider.cs`), `IRemoteImageProvider` (`JellyfinJav/Providers/R18/R18ImageProvider.cs`, `.../AsianscreensPersonImageProvider.cs`, `.../WarashiPersonImageProvider.cs`), `IExternalId` (`R18ExternalId.cs`, `AsianscreensExternalId.cs`, `WarashiExternalId.cs`), `IHasWebPages` (`JellyfinJav/Plugin.cs`), `IHasOrder` (R18 providers, order `99`).
- Host services consumed via constructor injection: `ILibraryManager`, `ILogger<T>`, `IApplicationPaths`, `IXmlSerializer`.

**HTML scraping / parsing:**
- AngleSharp — declared version **0.25.0** in `Directory.Packages.props`. Used in `JellyfinJav/Api/R18Client.cs` (imported, effectively unused for the JSON path) and `JellyfinJav/Api/WarashiClient.cs` (`BrowsingContext.New()`, `QuerySelectorAll`, `IDocument`). Note `R18Client` creates `new BrowsingContext()` per call (`R18Client.cs:72`, `:127`) without ever parsing HTML.

**Testing:**
- NUnit **4.2.2** — `Tests/R18ClientTest.cs` (`[Test]`, `Assert.Multiple`, `Assert.That`).
- `Microsoft.NET.Test.Sdk` **17.12.0**, `NUnit3TestAdapter` **4.6.0**, `NUnit.Analyzers` **4.4.0** (`Directory.Packages.props`).
- Global using `NUnit.Framework` injected via `<Using Include="NUnit.Framework" />` in `Tests/Tests.csproj`.

**Build/Dev:**
- `dotnet build` — canonical build: `dotnet build JellyfinJav/JellyfinJav.csproj`.
- `build.sh` — `dotnet build` in `JellyfinJav/`, then `docker-compose kill && docker-compose up -d`.
- `package.py` — builds Release, copies the DLL and `AngleSharp.dll` into `release/<version>/`, zips it, computes an MD5 checksum, and prepends a version row to `manifest.json`.
- Docker Compose (`docker-compose.yml`) — `jellyfin/jellyfin:latest`, host port `127.0.0.1:8896:8096`, mounts `./videos` read-only and a plugin DLL into `/config/plugins/JellyfinJav/`.
- GitHub Actions — `.github/workflows/dotnetcore.yml`.

## Key Dependencies

**Critical:**
- `Jellyfin.Controller` 12.0.0 / `Jellyfin.Model` 12.0.0 — every provider type, entity (`Movie`, `Person`), and result type (`MetadataResult<T>`, `RemoteSearchResult`, `RemoteImageInfo`) comes from here. `ExcludeAssets="runtime"` is mandatory.
- `AngleSharp` 0.25.0 — the only HTML parser; all Warashi scraping breaks if removed. API surface used (`BrowsingContext.New()`, `Context.OpenAsync(req => req.Content(html))`, `QuerySelector`) is compatible with 0.9–1.x.
- `System.Drawing.Common` 10.0.0 — used by `JellyfinJav/Providers/Utility.cs` (`Bitmap`, `Graphics`, `ImageFormat.Jpeg`) to crop full DVD covers to a 379×538 front cover. On .NET 6+ this package is **Windows-only**; a Linux Jellyfin host needs `libgdiplus` or the crop path fails.
- `Newtonsoft.Json` — used directly in `JellyfinJav/Api/R18Client.cs` (`JObject.Parse`, `JToken.Select`) but **not declared** in `Directory.Packages.props` or the csproj. It arrives transitively (restore artifacts show `Newtonsoft.Json/9.0.1`). This is a latent break: a transitive-graph change can remove it.

**Infrastructure:**
- `System.Text.RegularExpressions` 4.3.1 — pinned centrally and referenced by `JellyfinJav/JellyfinJav.csproj`, but on `net10.0` this is part of the shared framework; the legacy package is redundant.
- `System.Net.Http` 4.3.4 — pinned in `Directory.Packages.props` but no longer referenced by any project (removed from `Tests/Tests.csproj`); dead pin.
- `FlareSolverrSharp` **1.0.463** — pinned and referenced in `JellyfinJav/JellyfinJav.csproj`, but **no source file uses it** (verified by search across `JellyfinJav/`). It is retained deliberately per `docs/superpowers/specs/2026-11-27-jellyfin-12.4-design.md` ("Leave the unused `FlareSolverrSharp` reference ... unless they break the build"), but it drags in `Polly`, `Polly.Core`, and `Newtonsoft.Json` transitively.
- `StyleCop.Analyzers` 1.2.0-beta.556 — referenced only by `Tests/Tests.csproj`; `JellyfinJav/JellyfinJav.csproj` does **not** reference it even though the source is full of `SA16xx` pragmas. `EnforceCodeStyleInBuild` is `false` in both projects.

**Version drift (declared vs. resolved):**
`Directory.Packages.props` is authoritative for the next restore, but existing artifacts were produced from different versions:

| Package | `Directory.Packages.props` | `obj/project.assets.json` | `bin/Release/net10.0/JellyfinJav.deps.json` |
|---|---|---|---|
| AngleSharp | 0.25.0 | 1.0.0 | 1.0.0 |
| FlareSolverrSharp | 1.0.463 | 1.2.0 | 1.2.0 |
| Jellyfin.Controller / Model | 12.0.0 | 12.0.0 | absent (`ExcludeAssets=runtime`) |
| System.Drawing.Common | 10.0.0 | 10.0.0 | 10.0.0 |
| Newtonsoft.Json (transitive) | not pinned | 9.0.1 | 9.0.1 |

Any version claim should be re-verified with a clean `dotnet restore` before being relied on.

## Configuration

**Environment:**
- **No environment variables are read by the plugin.** No `.env` file, no `appsettings*.json`, no `IConfiguration` usage anywhere in `JellyfinJav/`.
- Plugin settings are a Jellyfin `BasePluginConfiguration` serialized by the host: `JellyfinJav/PluginConfiguration.cs` defines `ActressNameOrder` (`FirstLast` | `LastFirst`, default `LastFirst`), `VideoDisplayName` (`CodeTitle` | `Title`, default `Title`), and `EnableActresses` (default `true`).
- Settings are persisted by Jellyfin under its own plugin configuration directory via `IApplicationPaths` / `IXmlSerializer` (constructor of `JellyfinJav/Plugin.cs`).
- The configuration page is `JellyfinJav/config_page.html`, surfaced by `Plugin.GetPages()` with `EmbeddedResourcePath = "JellyfinJav.config_page.html"`.
  - **Build-config caveat:** the current `JellyfinJav/JellyfinJav.csproj` does **not** contain `<EmbeddedResource Include="config_page.html" />` (the pre-migration version did). The default .NET SDK does not embed `.html` files, so `GetPages()` will point at a missing resource until that item is restored.
- Plugin identity: GUID `1d5fffc2-1028-4553-9660-bd4966899e44` in `JellyfinJav/Plugin.cs:29`, `manifest.json`, `JellyfinJav/config_page.html:46`, and `package.py`. Must not change (upgrade continuity).

**Build:**
- `Directory.Packages.props` — central version pins.
- `JellyfinJav/JellyfinJav.csproj` — `net10.0`, `Nullable=enable`, `ImplicitUsings=enable`, `GenerateDocumentationFile=true`, `TreatWarningsAsErrors=false`.
- `Tests/Tests.csproj` — `net10.0`, `IsTestProject=true`, project reference to `JellyfinJav.csproj`.
- `JellyfinJav.sln` — VS17 solution containing `JellyfinJav`, `Tests`, and `.editorconfig` as a solution item.
- `.editorconfig` — only suppresses `SA1512` for `*.cs`.
- **Missing:** no `AssemblyVersion`/`FileVersion` property in `JellyfinJav.csproj`, yet `package.py` reads `./PropertyGroup/AssemblyVersion` (`package.py:12`). Packaging will raise on a missing element until the version properties are restored. The last shipped version was `2025.05.17` (`release/2025.05.17/meta.json`).
- `manifest.json` — Jellyfin plugin catalog consumed from `https://raw.githubusercontent.com/Kyuhaku/JellyfinJAV/master/manifest.json`. Its newest row still advertises `version 2025.05.17` / `targetAbi 10.10.7.0`, i.e. the catalog has not yet been republished for the 12.x build.

**Dev environment observation:**
The machine used for this analysis has only SDK `6.0.428` installed (`dotnet --list-sdks`), so `net10.0` cannot be built or tested locally without installing the .NET 10 SDK (`dotnet-install.ps1` is vendored for that purpose).

## Platform Requirements

**Development:**
- .NET 10 SDK (required by `net10.0`).
- Docker + Docker Compose for the `build.sh` dev loop (`docker-compose.yml`).
- Python 3 for `package.py`.
- `docker-compose.yml` is **stale** relative to the current target: it mounts `./JellyfinJav/bin/Debug/net50/JellyfinJav.dll` and `anglesharp/0.14.0/lib/netstandard2.0/AngleSharp.dll`. It must be updated to `net10.0` and the pinned AngleSharp version before the container will load this build.
- `.github/workflows/dotnetcore.yml` is **stale**: `actions/setup-dotnet@v3` with `dotnet-version: 5.0.x` on `ubuntu-latest`, then `dotnet restore`/`dotnet test` in `Tests`. A .NET 5 SDK cannot build `net10.0`, so CI cannot currently pass.

**Production:**
- Jellyfin **12.x** server (12.4 per `docs/superpowers/specs/2026-11-27-jellyfin-12.4-design.md`), running on .NET 10.
- Library content type must be **movies** (README and `R18Provider.Supports`/`R18ImageProvider.Supports(item is Movie)`).
- Distribution: zipped plugin (`jellyfinjav_<version>.zip` containing `JellyfinJav.dll` + `AngleSharp.dll`) attached to a GitHub Release, referenced from `manifest.json`. `targetAbi` in the catalog is a minimum-version gate.
- Linux hosts need `libgdiplus` for `System.Drawing.Common` (`Utility.CropThumb`).
- Outbound HTTPS/HTTP access to `r18.dev`, `awsimgsrc.dmm.com`, `pics.dmm.co.jp`, and `warashi-asian-pornstars.fr` is required at metadata-refresh time.

---

*Stack analysis: 2026-11-27*
