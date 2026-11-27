---
last_mapped_commit: 127e42a7db96addaecc07ced5e91c0a2d83afe59
last_mapped_at: 2026-11-27
---
<!-- refreshed: 2026-11-27 -->
# Architecture

**Analysis Date:** 2026-11-27

## System Overview

This repository is a **Jellyfin metadata plugin** — a class library (no `Main`) that the Jellyfin host loads and reflects over. It exposes remote metadata and image providers for Japanese adult video (JAV): one movie provider (`R18`) and two person providers (`Asianscreens`, `Warashi`). Each provider is an adapter that translates Jellyfin's provider contracts into calls on an HTML/JSON scraper client and back into Jellyfin model objects.

```text
┌──────────────────────────────────────────────────────────────────────┐
│                     Jellyfin Host (12.x, .NET 10)                    │
│   IRemoteMetadataProvider<TItem,TLookupInfo> / IRemoteImageProvider  │
│   IExternalId / IHasWebPages / BasePlugin<PluginConfiguration>       │
└───────────────┬──────────────────────────────┬───────────────────────┘
                │ reflection discovery          │ HTTP API (config page)
                ▼                               ▼
┌───────────────────────────────────┐  ┌────────────────────────────────┐
│  Plugin shell                     │  │  Config UI (browser)           │
│  `JellyfinJav/Plugin.cs`          │  │  `JellyfinJav/config_page.html`│
│  `JellyfinJav/PluginConfiguration.cs`│ │  ApiClient.get/updatePlugin-  │
│  `JellyfinJav/Extensions.cs`      │  │  Configuration(guid)           │
└───────────────┬───────────────────┘  └────────────────────────────────┘
                │ Plugin.Instance (global singleton)
                ▼
┌──────────────────────────────────────────────────────────────────────┐
│  Provider layer (Jellyfin adapters)                                  │
│  `Providers/R18/R18Provider.cs`          (Movie metadata)            │
│  `Providers/R18/R18ImageProvider.cs`     (Movie cover)               │
│  `Providers/R18/R18ExternalId.cs`        (R18 id URL)                │
│  `Providers/Asianscreens/AsianscreensPersonProvider.cs`              │
│  `Providers/Asianscreens/AsianscreensPersonImageProvider.cs`         │
│  `Providers/Asianscreens/AsianscreensExternalId.cs`                  │
│  `Providers/Warashi/WarashiPersonProvider.cs`                        │
│  `Providers/Warashi/WarashiPersonImageProvider.cs`                   │
│  `Providers/Warashi/WarashiExternalId.cs`                            │
│  `Providers/Utility.cs` (filename code, display name, cover crop)    │
└───────────────┬──────────────────────────────────────────────────────┘
                │ static/instance calls
                ▼
┌──────────────────────────────────────────────────────────────────────┐
│  Scraper layer (`Api/`)                                              │
│  `Api/R18Client.cs`        r18.dev JSON  -> Api.Video                │
│  `Api/WarashiClient.cs`    HTML (AngleSharp) -> Api.Actress          │
│  `Api/AsianscreensClient.cs`  (empty file; type referenced, missing) │
└───────────────┬──────────────────────────────────────────────────────┘
                ▼
┌──────────────────────────────────────────────────────────────────────┐
│  Domain models (`Api/`)                                              │
│  `Api/Video.cs`, `Api/Actress.cs`  (readonly structs)                │
│  `Api/VideoResult.cs`, `Api/ActressResult.cs` (mutable result structs)│
└──────────────────────────────────────────────────────────────────────┘
                │ HTTPS
                ▼
   r18.dev · warashi-asian-pornstars.fr · asianscreens.com · DMM image CDN
```

## Component Responsibilities

| Component | Responsibility | File |
|-----------|----------------|------|
| Plugin shell | Registers plugin GUID/name, exposes config page, holds `Plugin.Instance` | `JellyfinJav/Plugin.cs` |
| Plugin configuration | Persisted options: actress name order, video display name, `EnableActresses` | `JellyfinJav/PluginConfiguration.cs` |
| Config page | Jellyfin dashboard UI bound to plugin configuration API | `JellyfinJav/config_page.html` |
| R18 movie provider | Filename/provider-id lookup → r18.dev → `MetadataResult<Movie>` with people | `JellyfinJav/Providers/R18/R18Provider.cs` |
| R18 image provider | DMM cover URL probing → `RemoteImageInfo`; crops full DVD cover on fetch | `JellyfinJav/Providers/R18/R18ImageProvider.cs` |
| R18 external id | Maps stored `R18` provider id to an r18.dev detail URL | `JellyfinJav/Providers/R18/R18ExternalId.cs` |
| Asianscreens person provider | Name/provider-id lookup → actress metadata as `Person` | `JellyfinJav/Providers/Asianscreens/AsianscreensPersonProvider.cs` |
| Asianscreens image provider | Actress headshot as `RemoteImageInfo` | `JellyfinJav/Providers/Asianscreens/AsianscreensPersonImageProvider.cs` |
| Asianscreens external id | Maps stored id to asianscreens.com URL | `JellyfinJav/Providers/Asianscreens/AsianscreensExternalId.cs` |
| Warashi person provider | Same person flow against warashi-asian-pornstars.fr | `JellyfinJav/Providers/Warashi/WarashiPersonProvider.cs` |
| Warashi image provider | Actress headshot as `RemoteImageInfo` | `JellyfinJav/Providers/Warashi/WarashiPersonImageProvider.cs` |
| Warashi external id | Declares `Warashi` key with `"unsupported"` URL format | `JellyfinJav/Providers/Warashi/WarashiExternalId.cs` |
| Shared utility | Original title recovery, JAV code extraction, display-name rules, cover crop | `JellyfinJav/Providers/Utility.cs` |
| String extensions | `Trim(value)`, `TrimStart(value)`, `TrimEnd(value)` helpers | `JellyfinJav/Extensions.cs` |
| R18 scraper | Search and load video JSON from r18.dev into `Video` | `JellyfinJav/Api/R18Client.cs` |
| Warashi scraper | Search and load actress HTML into `Actress` | `JellyfinJav/Api/WarashiClient.cs` |
| Asianscreens scraper | **Not implemented** — `Api/AsianscreensClient.cs` is a 0-byte file | `JellyfinJav/Api/AsianscreensClient.cs` |
| Video model | Immutable video record with equality operators and `ToString` dump | `JellyfinJav/Api/Video.cs` |
| Actress model | Immutable actress record with equality operators | `JellyfinJav/Api/Actress.cs` |
| Search result models | Mutable structs for search hits (`Code`/`Id`/`Cover`, `Name`/`Id`/`Cover`) | `JellyfinJav/Api/VideoResult.cs`, `JellyfinJav/Api/ActressResult.cs` |
| Tests | Live-network NUnit tests against `R18Client` | `Tests/R18ClientTest.cs` |

## Pattern Overview

**Overall:** Layered adapter / anti-corruption layer around web scrapers, discovered by host reflection.

**Key Characteristics:**
- No executable entry point and no explicit service registration (`IPluginServiceRegistrator` is not used). Jellyfin discovers `Plugin` and every `IRemoteMetadataProvider`, `IRemoteImageProvider`, and `IExternalId` implementation by scanning the plugin assembly.
- Providers are instantiated by the host; constructors take only Jellyfin services (`ILibraryManager`, `ILogger<T>`). Scraper clients are static (`R18Client`, `WarashiClient`) or instance-based (`AsianscreensClient`, expected).
- Each provider family is a folder under `Providers/` and is a triad: metadata provider + image provider + external id.
- Scrapers return plain domain structs (`Video`, `Actress`); providers are the only place that knows Jellyfin model types (`Movie`, `Person`, `MetadataResult<T>`, `RemoteSearchResult`, `RemoteImageInfo`).
- Shared state is process-global: `Plugin.Instance`, static `HttpClient` fields, static `IBrowsingContext` fields.

## Layers

**Plugin shell:**
- Purpose: Plugin identity, lifecycle, configuration surface.
- Location: `JellyfinJav/Plugin.cs`, `JellyfinJav/PluginConfiguration.cs`, `JellyfinJav/config_page.html`
- Contains: `BasePlugin<PluginConfiguration>`, `IHasWebPages`, config enums (`ActressNameOrder`, `VideoDisplayName`), embedded HTML UI.
- Depends on: `MediaBrowser.Common.Plugins`, `MediaBrowser.Model.Plugins`, `MediaBrowser.Model.Serialization`.
- Used by: Jellyfin host; `Utility` and providers read `Plugin.Instance?.Configuration`.

**Provider layer:**
- Purpose: Translate Jellyfin provider contracts to scraper calls and back.
- Location: `JellyfinJav/Providers/R18/`, `JellyfinJav/Providers/Asianscreens/`, `JellyfinJav/Providers/Warashi/`, `JellyfinJav/Providers/Utility.cs`
- Contains: `IRemoteMetadataProvider<Movie, MovieInfo>`, `IRemoteMetadataProvider<Person, PersonLookupInfo>`, `IRemoteImageProvider`, `IExternalId`, `IHasOrder`.
- Depends on: `JellyfinJav.Api`, Jellyfin Controller/Model, `Microsoft.Extensions.Logging`.
- Used by: Jellyfin host metadata/image refresh pipeline.

**Scraper layer:**
- Purpose: HTTP fetch + parse remote sites into domain structs; no Jellyfin types.
- Location: `JellyfinJav/Api/R18Client.cs`, `JellyfinJav/Api/WarashiClient.cs`, `JellyfinJav/Api/AsianscreensClient.cs`
- Contains: static search/load methods, AngleSharp `IBrowsingContext`, JSON parsing via Newtonsoft `JObject`, regex normalization.
- Depends on: `System.Net.Http`, AngleSharp, Newtonsoft.Json, `JellyfinJav.Api` models.
- Used by: provider layer and `Tests/R18ClientTest.cs` (tests call `R18Client` directly).

**Domain models:**
- Purpose: Transport-neutral representation of scraped entities.
- Location: `JellyfinJav/Api/Video.cs`, `JellyfinJav/Api/Actress.cs`, `JellyfinJav/Api/VideoResult.cs`, `JellyfinJav/Api/ActressResult.cs`
- Contains: readonly structs with public readonly fields; mutable structs for search results.
- Depends on: `System` only.
- Used by: scrapers, providers, tests.

**Test layer:**
- Purpose: Exercise scraper behavior against live r18.dev.
- Location: `Tests/R18ClientTest.cs`, `Tests/Tests.csproj`
- Contains: NUnit `[Test]` methods asserting on `R18Client.Search`, `SearchFirst`, `LoadVideo`.
- Depends on: `JellyfinJav` via `ProjectReference`; NUnit 4.
- Used by: `dotnet test Tests/Tests.csproj`.

## Data Flow

### Primary Request Path — Movie Metadata

1. Jellyfin calls `R18Provider.GetMetadata(MovieInfo, CancellationToken)` (`JellyfinJav/Providers/R18/R18Provider.cs:46`).
2. Provider recovers the pre-refresh title through `Utility.GetVideoOriginalTitle(info, libraryManager)` (`JellyfinJav/Providers/Utility.cs:24`), which queries `ILibraryManager.GetItemList(InternalItemsQuery{Name})` and prefers `OriginalTitle`.
3. If `info.ProviderIds` contains `R18`, call `R18Client.LoadVideo(id)`; otherwise extract a code with `Utility.ExtractCodeFromFilename` (`JellyfinJav/Providers/Utility.cs:43`, regex `([A-Za-z]+)-(\d+)`) and call `R18Client.SearchFirst(code)` (`JellyfinJav/Providers/R18/R18Provider.cs:56-69`).
4. `R18Client.Search` GETs `https://r18.dev/videos/vod/movies/detail/-/dvd_id={code}/json`, parses `content_id` and `images.jacket_image.large2` into `VideoResult` (`JellyfinJav/Api/R18Client.cs:68-102`).
5. `R18Client.LoadVideo` GETs `https://r18.dev/videos/vod/movies/detail/-/combined={id}/json`, parses `dvd_id`, `title_en`, `actresses[].name_romaji`, `categories[].name_en`, `label_name_en`, `jacket_full_url`, `release_date`, normalizes title/actress names, and constructs `Video` (`JellyfinJav/Api/R18Client.cs:124-176`).
6. Provider maps `Video` to `Movie` (`Name` from `Utility.CreateVideoDisplayName`, `OriginalTitle`, `PremiereDate`, `ProviderIds["R18"]`, `Studios`, `Genres`) and adds actors via `AddActressesToPeople` → `PeopleHelper.AddPerson` (`JellyfinJav/Providers/R18/R18Provider.cs:80-173`).
7. Returns `MetadataResult<Movie>` with `HasMetadata = true`; on any missing data returns a default `MetadataResult<Movie>` (`HasMetadata` false).

### Movie Image Path

1. Jellyfin calls `R18ImageProvider.GetImages(BaseItem, CancellationToken)` (`JellyfinJav/Providers/R18/R18ImageProvider.cs:33`).
2. Provider reads `item.GetProviderId("R18")`; empty id → empty collection.
3. Builds three candidate DMM cover URLs and probes each with a fresh `HttpClient` in `GetValidImageUrl` (`JellyfinJav/Providers/R18/R18ImageProvider.cs:41-48,90-123`).
4. Returns one `RemoteImageInfo { Type = Primary }`; `Supports` restricts to `Movie` (`JellyfinJav/Providers/R18/R18ImageProvider.cs:88`).
5. On selection, `GetImageResponse` GETs the image and calls `Utility.CropThumb` (`JellyfinJav/Providers/Utility.cs:77`), which draws source rect `(421, 0, 379, 538)` into a new bitmap, saves a JPEG to the temp directory, and swaps `HttpResponseMessage.Content`.

### Person Metadata Path

1. Jellyfin calls `WarashiPersonProvider.GetMetadata(PersonLookupInfo, CancellationToken)` (`JellyfinJav/Providers/Warashi/WarashiPersonProvider.cs:46`) or the Asianscreens equivalent (`JellyfinJav/Providers/Asianscreens/AsianscreensPersonProvider.cs:46`).
2. Provider id present → `LoadActress(id)`; otherwise `SearchFirst(info.Name)` (`JellyfinJav/Providers/Warashi/WarashiPersonProvider.cs:51-58`).
3. `WarashiClient.SearchFirst` POSTs a form to `http://warashi-asian-pornstars.fr/en/s-12/search`, parses the exact-match link, then `LoadActress` GETs the profile and parses name, birthdate, birthplace, cover via AngleSharp (`JellyfinJav/Api/WarashiClient.cs:63-179`).
4. Provider maps `Actress` to `Person`: `ProviderIds["Warashi"]`, `PremiereDate = Birthdate`, `ProductionLocations = [Birthplace]`, `Overview = "\u200B"` (zero-width space to prevent endless refreshes), `HasMetadata = true` (`JellyfinJav/Providers/Warashi/WarashiPersonProvider.cs:65-80`).

### Person Image Path

1. `WarashiPersonImageProvider.GetImages` / `AsianscreensPersonImageProvider.GetImages` reads the provider id (`JellyfinJav/Providers/Warashi/WarashiPersonImageProvider.cs:25`).
2. Re-loads the actress profile via the scraper, returns `RemoteImageInfo { Type = Primary, Url = Cover }`, or an empty array when no cover exists.
3. `Supports` restricts to `Person`; `GetImageResponse` proxies the raw image bytes.

### Configuration Flow

1. Jellyfin renders `PluginPageInfo` from `Plugin.GetPages()`, pointing at embedded resource `"{namespace}.config_page.html"` = `JellyfinJav.config_page.html` (`JellyfinJav/Plugin.cs:32-42`).
2. Page script reads/writes configuration through `ApiClient.getPluginConfiguration('1d5fffc2-1028-4553-9660-bd4966899e44')` and `ApiClient.updatePluginConfiguration(...)` (`JellyfinJav/config_page.html:46-67`).
3. Values bind to `PluginConfiguration.ActressNameOrder`, `.VideoDisplayName`, `.EnableActresses`; `ActressNameOrder` is consumed in `R18Provider.NormalizeActressName` (`JellyfinJav/Providers/R18/R18Provider.cs:132-140`) and `VideoDisplayName` in `Utility.CreateVideoDisplayName` (`JellyfinJav/Providers/Utility.cs:64-72`). `EnableActresses` is not read anywhere.

**State Management:**
- Jellyfin persists plugin configuration as XML through `BasePlugin<PluginConfiguration>` (`JellyfinJav/Plugin.cs:11-20`).
- No in-memory cache. Every metadata/image request performs fresh network calls.
- `Plugin.Instance` is a static singleton assigned in the constructor (`JellyfinJav/Plugin.cs:19,23`) and read by `Utility` and both person/video providers.

## Key Abstractions

**`Video` (readonly struct):**
- Purpose: Scraper-neutral video entity.
- Examples: `JellyfinJav/Api/Video.cs`
- Pattern: Public readonly fields (`Id`, `Code`, `Title`, `Actresses`, `Genres`, `Studio`, `BoxArt`, `Cover`, `ReleaseDate`), constructor-initialized, `==`/`!=`/`Equals`/`GetHashCode` overrides.

**`Actress` (readonly struct):**
- Purpose: Scraper-neutral person entity.
- Examples: `JellyfinJav/Api/Actress.cs`
- Pattern: Same immutable-field + equality pattern as `Video`.

**Scraper client (`R18Client`, `WarashiClient`, expected `AsianscreensClient`):**
- Purpose: Encapsulate site-specific HTTP and parsing; expose `Search`, `SearchFirst`, `LoadVideo`/`LoadActress`.
- Examples: `JellyfinJav/Api/R18Client.cs`, `JellyfinJav/Api/WarashiClient.cs`
- Pattern: Static class with static `HttpClient` and static AngleSharp `IBrowsingContext`; all parse helpers `private static`.

**Jellyfin provider triad:**
- Purpose: One metadata provider, one image provider, one external id per site.
- Examples: `JellyfinJav/Providers/R18/R18Provider.cs` + `R18ImageProvider.cs` + `R18ExternalId.cs`; same triad for `Asianscreens` and `Warashi`.
- Pattern: `Name` property returns the provider key (`R18`/`Asianscreens`/`Warashi`) and must match the `ProviderIds` dictionary key used in metadata results.

**`Utility` static helper:**
- Purpose: Cross-provider logic that cannot live in a single provider.
- Examples: `JellyfinJav/Providers/Utility.cs`
- Pattern: Static methods; reads `Plugin.Instance.Configuration` for display-name decisions; performs image manipulation with `System.Drawing`.

## Entry Points

**Plugin activation:**
- Location: `JellyfinJav/Plugin.cs`
- Triggers: Jellyfin host loads the assembly and constructs `Plugin(IApplicationPaths, IXmlSerializer)`.
- Responsibilities: Sets `Plugin.Instance`, declares GUID `1d5fffc2-1028-4553-9660-bd4966899e44`, name `Jellfin JAV`, and config page.

**Metadata provider entry points:**
- Location: `JellyfinJav/Providers/R18/R18Provider.cs:46` (`GetMetadata`), `:97` (`GetSearchResults`), `:127` (`GetImageResponse`); `JellyfinJav/Providers/Asianscreens/AsianscreensPersonProvider.cs:31,46,84`; `JellyfinJav/Providers/Warashi/WarashiPersonProvider.cs:31,46,84`
- Triggers: Jellyfin metadata refresh, identify/search dialogs, image download.
- Responsibilities: Query construction, scraper invocation, Jellyfin model mapping.

**Image provider entry points:**
- Location: `JellyfinJav/Providers/R18/R18ImageProvider.cs:33,74,82,88`; `.../WarashiPersonImageProvider.cs:23,49,55,61`; `.../AsianscreensPersonImageProvider.cs:23,49,55,61`
- Triggers: Jellyfin image refresh and image selection.
- Responsibilities: Candidate image URL enumeration, proxying image bytes.

**Test entry point:**
- Location: `Tests/R18ClientTest.cs`
- Triggers: `dotnet test Tests/Tests.csproj`.
- Responsibilities: Live assertions over `R18Client` search/load behavior.

## Architectural Constraints

- **Host model:** The plugin is a class library, not an app. There is no `Program.Main`; all execution is host-driven through reflection-discovered interfaces.
- **Target framework:** `net10.0` in both `JellyfinJav/JellyfinJav.csproj` and `Tests/Tests.csproj`, matched to Jellyfin 12.x on .NET 10. Local `dotnet --version` here is `6.0.428`, and `dotnet build JellyfinJav/JellyfinJav.csproj` fails with `NETSDK1045` — a .NET 10 SDK is required to build.
- **Host-supplied assemblies:** `Jellyfin.Controller` and `Jellyfin.Model` are referenced with `ExcludeAssets="runtime"` (`JellyfinJav/JellyfinJav.csproj:17-18`), so the plugin DLL must not ship them.
- **Central package versions:** All versions live in `Directory.Packages.props` (AngleSharp 0.25.0, Jellyfin 12.0.0, System.Drawing.Common 10.0.0, NUnit 4.2.2); project files must not add `Version=` attributes.
- **Discovery:** No `IPluginServiceRegistrator`, no `ServiceCollection` usage, no assembly attributes. Adding a provider requires only a public class implementing the interface in the compiled assembly.
- **Provider key coupling:** `Name`, `Key`, and `ProviderIds` keys must stay identical (`R18`, `Asianscreens`, `Warashi`) across `*Provider.cs`, `*ExternalId.cs`, and provider-id lookups. A mismatch silently disables id-based refresh and image lookup.
- **Library type:** The README requires Jellyfin library content type `movies`; person providers are only exercised through movie cast metadata.
- **Global state:** `Plugin.Instance` (`JellyfinJav/Plugin.cs:23`), static `HttpClient` in every provider and scraper, static `IBrowsingContext` in `R18Client`/`WarashiClient`, and `CultureInfo.CurrentCulture`-dependent name casing in `WarashiClient.NormalizeName` (`JellyfinJav/Api/WarashiClient.cs:157-165`).
- **Compile integrity (current source):** `Api/AsianscreensClient.cs` is a 0-byte file, but `AsianscreensPersonProvider` and `AsianscreensPersonImageProvider` both construct `new Api.AsianscreensClient()` (`JellyfinJav/Providers/Asianscreens/AsianscreensPersonProvider.cs:17`, `.../AsianscreensPersonImageProvider.cs:17`). The type does not exist anywhere in the tree, so the current source cannot compile. The `bin/` DLLs are stale artifacts from before the file was emptied.
- **Config resource registration:** `config_page.html` is no longer declared as `<EmbeddedResource>` in `JellyfinJav/JellyfinJav.csproj`, while `Plugin.GetPages()` requests `JellyfinJav.config_page.html`. The built `bin/Release/net10.0/JellyfinJav.dll` contains no `config_page` resource string, so the dashboard page cannot resolve from the current build.
- **Version metadata:** `AssemblyVersion`/`FileVersion` were removed from `JellyfinJav.csproj`, but `package.py` reads `./PropertyGroup/AssemblyVersion` and the `Jellyfin.Controller` `Version` attribute. Packaging fails against the current project layout; `manifest.json` still advertises `targetAbi` `10.10.7.0` and version `2025.05.17`.
- **Documentation drift:** `README.md` requires .NET 5, `.github/workflows/dotnetcore.yml` installs `5.0.x`, `docker-compose.yml` mounts `bin/Debug/net50` + AngleSharp 0.14.0, `CLAUDE.md` says `net80`/Jellyfin 10.10.7, and `Directory.Packages.props` pins Jellyfin 12.0.0. Only the csproj and the design note `docs/superpowers/specs/2026-11-27-jellyfin-12.4-design.md` describe the net10/12.4 intent.
- **Threading:** Fully async/await; `ConfigureAwait(false)` is used in most scraper and provider calls but omitted in `R18Provider.GetSearchResults` and `GetImageResponse`. Cancellation tokens are accepted by provider interfaces but not propagated into `R18Client.Search`/`LoadVideo`, which create their own `HttpClient` without a token.

## Anti-Patterns

### Per-call `HttpClient` creation

**What happens:** `R18Client.Search` and `R18Client.LoadVideo` each instantiate `new HttpClient()` per request, and `R18ImageProvider.GetValidImageUrl` creates a new `HttpClient` inside its loop (`JellyfinJav/Api/R18Client.cs:71,126`; `JellyfinJav/Providers/R18/R18ImageProvider.cs:96`). Meanwhile each provider class also holds a `private static readonly HttpClient`.
**Why it's wrong:** Socket exhaustion and DNS staleness under Jellyfin's long-running refresh loops; the per-request clients also ignore the configured headers on the static instance.
**Do this instead:** Use one injected/shared `HttpClient` (or `IHttpClientFactory`) per process, pass `CancellationToken`, and reuse it across `Search`, `LoadVideo`, and image probing.

### Duplicated person providers

**What happens:** `JellyfinJav/Providers/Asianscreens/AsianscreensPersonProvider.cs` and `JellyfinJav/Providers/Warashi/WarashiPersonProvider.cs` (and their image providers) are near-identical except for the provider key and client type.
**Why it's wrong:** Every person-flow fix must be applied twice; the two copies have already diverged (Asianscreens holds an instance `Client`, Warashi calls static methods).
**Do this instead:** Extract a shared person-provider base or delegate that takes an actress-lookup function and a provider key, and keep only the site-specific client in each folder.

### Inconsistent equality/hash contract on `Video`

**What happens:** `Video.operator ==` compares `Actresses`/`Genres` with `SequenceEqual`, but `GetHashCode` uses `this.Actresses.GetHashCode()` / `this.Genres.GetHashCode()` on the enumerable reference (`JellyfinJav/Api/Video.cs:72-120`).
**Why it's wrong:** Two videos that compare equal can have different hash codes, breaking dictionary/set usage and making equality-based tests order- and instance-dependent.
**Do this instead:** Compute hash codes from the same sequence contents used by `==` (e.g. fold over elements), or compare collection references consistently.

### Temp-file leak in cover cropping

**What happens:** `Utility.CropThumb` writes every cropped cover to `Path.GetTempPath()` and never deletes it (`JellyfinJav/Providers/Utility.cs:95-101`).
**Why it's wrong:** Long-running servers accumulate orphaned JPEGs; the stream is also left to the response lifetime.
**Do this instead:** Crop into a `MemoryStream`, dispose it with the response, and avoid filesystem round-trips entirely.

### Silently swallowed failures in image probing

**What happens:** `GetValidImageUrl` catches `Exception` and continues to the next candidate, logging nothing (`JellyfinJav/Providers/R18/R18ImageProvider.cs:106-118`).
**Why it's wrong:** Network/DNS/TLS failures are indistinguishable from "URL not found", so misconfiguration surfaces only as missing artwork.
**Do this instead:** Catch only `HttpRequestException`, log the failure through `ILogger<T>`, and rethrow cancellation as already done.

### Dead configuration option

**What happens:** `PluginConfiguration.EnableActresses` is exposed in the config page (`JellyfinJav/config_page.html:31-36`) but never read by any provider or utility.
**Why it's wrong:** The UI promises a behavior the plugin does not implement.
**Do this instead:** Gate `AddActressesToPeople` / person provider registration on the flag, or remove the option and the checkbox.

## Error Handling

**Strategy:** Defensive null/empty returns at scraper and provider boundaries; no exception-based control flow; logging through `ILogger<T>` with the `[JellyfinJav]` prefix.

**Patterns:**
- Scrapers return `null` (`Task<Video?>`, `Task<Actress?>`) or empty `IEnumerable` when HTTP fails or parsing misses; e.g. `R18Client.LoadVideo` returns `null` on non-success (`JellyfinJav/Api/R18Client.cs:136-139`), `WarashiClient.SearchFirst` returns `null` when no exact match (`JellyfinJav/Api/WarashiClient.cs:77-81`).
- Providers convert missing results into `new MetadataResult<Movie>()` / `new MetadataResult<Person>()` with `HasMetadata` false (`JellyfinJav/Providers/R18/R18Provider.cs:65,75`; `.../WarashiPersonProvider.cs:60-63`).
- Image providers return `Array.Empty<RemoteImageInfo>()` when ids/covers are absent (`JellyfinJav/Providers/R18/R18ImageProvider.cs:38,59`).
- `R18ImageProvider.GetValidImageUrl` catches `HttpRequestException`, `OperationCanceledException` (rethrow), and generic `Exception` (`JellyfinJav/Providers/R18/R18ImageProvider.cs:106-118`).
- `R18Client` JSON access is unchecked (`json["label_name_en"].ToString()`, `DateTime.ParseExact(dateString, ...)`), so malformed/absent fields throw rather than degrade (`JellyfinJav/Api/R18Client.cs:153-157`).
- `R18Client.SearchFirst` calls `results.FirstOrDefault().Id` on a struct without checking `Any()`, yielding a default `VideoResult` rather than a clear failure (`JellyfinJav/Api/R18Client.cs:111-113`).

## Cross-Cutting Concerns

**Logging:** `ILogger<T>` constructor injection in `R18Provider`, `AsianscreensPersonProvider`, `WarashiPersonProvider`; messages prefixed `[JellyfinJav]` and include the provider name and the object being scanned. Image providers and scraper clients have no logging. `Utility.CropThumb` and `Extensions` do not log.

**Validation:** Ad hoc `string.IsNullOrEmpty` checks on provider ids, JAV codes, and actress names; no FluentValidation or model validation. Filename parsing relies on a single regex `([A-Za-z]+)-(\d+)` in `Utility.ExtractCodeFromFilename`, which returns the original filename when no match.

**Authentication:** None. All remote sites are public; no API keys, no credential storage. The plugin makes anonymous HTTP requests with spoofed `User-Agent` headers (`Mozilla/5.0 ... Firefox/139.0` in `R18Client`, `Mozilla/5.0` in `R18ImageProvider`).

**Serialization:** Jellyfin plugin configuration via `IXmlSerializer`/`BasePluginConfiguration`; remote JSON via Newtonsoft `JObject` (`JellyfinJav/Api/R18Client.cs`); remote HTML via AngleSharp `IBrowsingContext` (`JellyfinJav/Api/WarashiClient.cs`).

**Concurrency:** All entry points are async; there is no shared mutable cache, but static `HttpClient`/`IBrowsingContext` instances are shared across concurrent refreshes.

---

*Architecture analysis: 2026-11-27*
