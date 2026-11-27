---
last_mapped_commit: 127e42a7db96addaecc07ced5e91c0a2d83afe59
last_mapped_at: 2026-11-27
---
# External Integrations

**Analysis Date:** 2026-11-27

## APIs & External Services

**Video metadata (JSON):**
- **r18.dev** — the sole movie metadata source. Queried by JAV code (`ABP-001`) or by r18 content id.
  - SDK/Client: hand-rolled `System.Net.Http.HttpClient` + `Newtonsoft.Json.Linq.JObject`. No generated client, no retry, no timeout override. All logic in `JellyfinJav/Api/R18Client.cs`.
  - Auth: **none** (anonymous). Requests are dressed up with browser-like headers set per call: `Host: r18.dev`, `Accept: application/xhtml+xml`, `Accept-Encoding: deflate`, `Accept-Language: en-US`, `User-Agent: Mozilla/5.0 (Windows NT 10.0; Win64; x64; rv:139.0) Gecko/20100101 Firefox/139.0` (`R18Client.cs:74-78`, `:129-133`).
  - Endpoints:
    - Search: `https://r18.dev/videos/vod/movies/detail/-/dvd_id={searchCode}/json` (`R18Client.cs:80`) → `content_id`, `images.jacket_image.large2`.
    - Detail: `https://r18.dev/videos/vod/movies/detail/-/combined={id}/json` (`R18Client.cs:135`) → `dvd_id`, `title_en`, `actresses[].name_romaji`, `categories[].name_en`, `label_name_en`, `jacket_full_url`, `release_date`.
  - Failure handling: any non-2xx returns an empty list / `null` (`R18Client.cs:97-101`, `:136-139`); no exception is surfaced to Jellyfin.
  - External ID link template: `https://r18.dev/videos/vod/movies/detail/-/id={0}/` (`JellyfinJav/Providers/R18/R18ExternalId.cs:18`).

**Cover images (CDN):**
- **DMM image hosts** — `R18ImageProvider` probes three URL patterns in order and uses the first that returns 2xx, falling back to the first pattern unconditionally (`JellyfinJav/Providers/R18/R18ImageProvider.cs:41-54`):
  1. `https://awsimgsrc.dmm.com/dig/digital/video/{id}/{id}pl.jpg`
  2. `https://pics.dmm.co.jp/mono/movie/adult/{id}/{id}pl.jpg`
  3. `https://awsimgsrc.dmm.com/dig/mono/movie/{id}/{id}pl.jpg`
  - Auth: none. `User-Agent: Mozilla/5.0` is set once on the shared client (`R18ImageProvider.cs:23`).
  - Post-processing: every downloaded cover is cropped in-process to the 379×538 front panel at x=421 (`JellyfinJav/Providers/Utility.cs:77-104`). The cropped JPEG is written to `Path.GetTempPath()` and **never deleted**, so temp files accumulate on the Jellyfin host.

**Actress metadata (HTML scraping):**
- **Warashi Asian Pornstars** — `JellyfinJav/Api/WarashiClient.cs`.
  - SDK/Client: `HttpClient` + AngleSharp (`BrowsingContext.New()`, `Context.OpenAsync(req => req.Content(html))`, `QuerySelector`/`QuerySelectorAll`). Selectors used: `.resultat-pornostar`, `.correspondance_exacte a`, `#pornostar-profil [itemprop=name]`, `[itemprop=birthDate]`, `[itemprop=birthPlace]`, `#pornostar-profil-photos-0 [itemprop=image]`, `#casting-profil-preview [itemprop=image]`.
  - Auth: **none**.
  - Endpoints (note: **plain HTTP**, not HTTPS):
    - Search: `POST http://warashi-asian-pornstars.fr/en/s-12/search` with form fields `recherche_critere=f`, `recherche_valeur={name}`, `x=0`, `y=0` (`WarashiClient.cs:24-32`, `:65-73`).
    - Detail: `http://warashi-asian-pornstars.fr/en/{slug}/anything/anything/{id}` (`WarashiClient.cs:97`), where the id is stored as `"{slug}/{numericId}"`.
    - Image base: `http://warashi-asian-pornstars.fr` + relative `src` (`WarashiClient.cs:42`, `:178`).
  - External ID: `UrlFormatString => "unsupported"` (`JellyfinJav/Providers/Warashi/WarashiExternalId.cs:18`) — no clickable link.

- **Asianscreens** — intended second actress source, **currently non-functional**.
  - `JellyfinJav/Api/AsianscreensClient.cs` is a **0-byte file**, yet `JellyfinJav/Providers/Asianscreens/AsianscreensPersonProvider.cs:17` and `AsianscreensPersonImageProvider.cs:17` instantiate `new Api.AsianscreensClient()` and call `Client.Search(...)`, `Client.SearchFirst(...)`, `Client.LoadActress(...)`. The provider family cannot compile, and no scraping implementation or endpoint list exists for it.
  - Only surviving reference: external ID template `https://www.asianscreens.com/{0}.asp` (`JellyfinJav/Providers/Asianscreens/AsianscreensExternalId.cs:18`).
  - Auth: none (by design).

**AI/LLM services:** Not applicable — no model providers, embeddings, or vector stores.

**Payment/email/SMS:** Not applicable.

## Data Storage

**Databases:**
- **None owned by the plugin.** No connection string, no ORM, no EF Core usage in `JellyfinJav/`. (`Microsoft.EntityFrameworkCore` 10.0.11 appears in `JellyfinJav/obj/project.assets.json` only because it is a transitive dependency of `Jellyfin.Controller`; `ExcludeAssets="runtime"` keeps it out of the shipped plugin.)
- All metadata is returned as in-memory `MetadataResult<T>` / `RemoteImageInfo` objects and persisted by the Jellyfin host in its own library database. The plugin's only durable state is the host-serialized `PluginConfiguration` (`JellyfinJav/PluginConfiguration.cs`).

**File Storage:**
- Local filesystem only, and only for transient image cropping: `File.Open(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName() + ".jpg"), FileMode.Create)` in `JellyfinJav/Providers/Utility.cs:95`. No S3/Blob/GCS, no cleanup of these temp files.

**Caching:**
- **None.** No `IMemoryCache`, no HTTP cache, no on-disk cache. Every metadata refresh re-hits r18.dev, DMM CDNs, or Warashi. `R18ImageProvider` deliberately probes up to three image URLs per request (`R18ImageProvider.cs:90-123`).

## Authentication & Identity

**Auth Provider:**
- **None.** The plugin makes only anonymous outbound calls and exposes no login surface. There are no API keys, tokens, cookies, or credential files in the repo (no `.env`, no `secrets.*`, no user-secrets id).
- Identity keys written into Jellyfin `ProviderIds`:
  - `"R18"` → r18.dev `content_id` (movies) — `JellyfinJav/Providers/R18/R18Provider.cs:87`
  - `"Asianscreens"` → asianscreens actress id (persons) — `AsianscreensPersonProvider.cs:71`
  - `"Warashi"` → `"{slug}/{numericId}"` (persons) — `WarashiPersonProvider.cs:71`
- Provider lookup order is `IHasOrder` = `99` for both R18 providers (`R18Provider.cs:43`, `R18ImageProvider.cs:30`).

**Inbound authentication:**
- The configuration page `JellyfinJav/config_page.html` uses the dashboard's own `ApiClient.getPluginConfiguration` / `ApiClient.updatePluginConfiguration` with the plugin GUID, so authentication is entirely Jellyfin's session auth. The plugin adds none.

## Monitoring & Observability

**Error Tracking:**
- None (no Sentry/AppInsights/OpenTelemetry).

**Logs:**
- `Microsoft.Extensions.Logging.ILogger<T>` injected from the Jellyfin host into `R18Provider`, `AsianscreensPersonProvider`, and `WarashiPersonProvider` (constructor parameters), emitting `LogInformation` lines prefixed `[JellyfinJav]`, e.g. `"[JellyfinJav] R18 - Searching r18.dev: "` (`R18Provider.cs:51-78`).
- Scraper classes (`R18Client`, `WarashiClient`) are `static` and have **no logger** — their failures are silent (empty list / `null`).
- Logging is string-concatenated rather than structured/templated, and several messages interpolate whole `Video` structs via `ToString()`.

## CI/CD & Deployment

**Hosting:**
- Distribution target is a **Jellyfin plugin repository**: `manifest.json` at the repo root, fetched by servers from `https://raw.githubusercontent.com/Kyuhaku/JellyfinJAV/master/manifest.json` (README).
- Binaries are published as GitHub Releases on `https://github.com/Kyuhaku/JellyfinJAV/releases/download/{version}/jellyfinjav_{version}.zip`; `manifest.json` rows carry `sourceUrl`, `checksum` (MD5 of the zip), `targetAbi`, `timestamp`, `version`. Older rows point at the previous owner's repo `imaginary-upside/JellyfinJav`.
- Catalog metadata: category `Metadata`, name `JellyfinJav`, owner `kyuhaku (current), imaginary-upside (former)`, GUID `1d5fffc2-1028-4553-9660-bd4966899e44`.

**CI Pipeline:**
- `.github/workflows/dotnetcore.yml` — name `.NET Core`; triggers on push and pull_request to `master`; `runs-on: ubuntu-latest`; steps: `actions/checkout@v4`, `actions/setup-dotnet@v3` with `dotnet-version: 5.0.x`, `dotnet restore` and `dotnet test --no-restore --verbosity normal` with `working-directory: Tests`.
- The pipeline cannot build the current `net10.0` projects (SDK 5.0.x), and the test suite hits live r18.dev, so CI is both stale and network-dependent.
- No container registry publishing, no signing, no artifact upload step.

**Release automation:**
- `package.py` is the manual release path: reads `AssemblyVersion` and the `Jellyfin.Controller` version from `JellyfinJav/JellyfinJav.csproj`, runs `dotnet build --configuration Release`, copies `JellyfinJav/bin/Release/net80/JellyfinJav.dll` and `~/.nuget/packages/anglesharp/1.1.2/lib/netstandard2.0/AngleSharp.dll`, zips to `release/jellyfinjav_{version}.zip`, then rewrites `manifest.json` with the MD5 checksum.
- The script's hardcoded paths (`net80`, AngleSharp `1.1.2`) are stale for the `net10.0` / AngleSharp `0.25.0` target, and it reads an `AssemblyVersion` property that the current csproj no longer defines.

## Environment Configuration

**Required env vars:**
- **None.** The plugin reads no environment variables; all configuration comes from Jellyfin's plugin configuration XML.

**Secrets location:**
- No secrets exist in the repo. No `.env`, `appsettings*.json`, `secrets.*`, or credential files were found. Nothing needs to be provisioned to run the plugin beyond network access.

## Webhooks & Callbacks

**Incoming:**
- None. The plugin registers no HTTP routes or controllers. The only inbound surface is Jellyfin's own plugin-configuration page (`JellyfinJav/config_page.html`, served by the dashboard) and the provider interfaces the host calls.

**Outgoing:**
- None (no webhook registration, no push notifications, no telemetry beacons).
- Outbound network calls are limited to the scrapers/CDNs listed above:
  `r18.dev`, `awsimgsrc.dmm.com`, `pics.dmm.co.jp`, `warashi-asian-pornstars.fr` (HTTP), and `www.asianscreens.com` (link template only).

## Jellyfin Host Contract

The "integration" that matters most for correctness is the in-process Jellyfin API surface:

| Contract | Implementation | File |
|---|---|---|
| Plugin lifecycle + config page | `BasePlugin<PluginConfiguration>`, `IHasWebPages` | `JellyfinJav/Plugin.cs` |
| Movie metadata | `IRemoteMetadataProvider<Movie, MovieInfo>`, `IHasOrder` | `JellyfinJav/Providers/R18/R18Provider.cs` |
| Movie images | `IRemoteImageProvider` (`Supports(item is Movie)`) | `JellyfinJav/Providers/R18/R18ImageProvider.cs` |
| Person metadata | `IRemoteMetadataProvider<Person, PersonLookupInfo>` | `JellyfinJav/Providers/Asianscreens/AsianscreensPersonProvider.cs`, `JellyfinJav/Providers/Warashi/WarashiPersonProvider.cs` |
| Person images | `IRemoteImageProvider` (`Supports(item is Person)`) | `.../AsianscreensPersonImageProvider.cs`, `.../WarashiPersonImageProvider.cs` |
| External id links | `IExternalId` (`R18`, `Asianscreens`, `Warashi`) | `.../R18ExternalId.cs`, `.../AsianscreensExternalId.cs`, `.../WarashiExternalId.cs` |
| Library lookup for original title | `ILibraryManager.GetItemList(new InternalItemsQuery { Name = ... })` | `JellyfinJav/Providers/Utility.cs:24-38` |
| People merge | `PeopleHelper.AddPerson` | `JellyfinJav/Providers/R18/R18Provider.cs:172` |

---

*Integration audit: 2026-11-27*
