# FlareSolverr-backed R18 + Javdatabase provider design

Date: 2026-12-13
Status: proposed

## Intent and why

r18.dev is now behind Cloudflare Bot Management. Every request from a plain
HTTP client - the JSON API, detail pages, even the database dump page -
returns `403` with a `Just a moment...` challenge. `R18Client` treats that
as "no results", so JAV lookups silently return nothing (`R18 - No results
found for code: NKKD-119`). This affects every scraper project that talks
to r18.dev, not just this plugin.

The plugin already references `FlareSolverrSharp` but never uses it, and
the owner's server does not run FlareSolverr (PhoenixAdult logs
`Connection refused (localhost:8191)`). Meanwhile javdatabase.com is
reachable and serves complete, structured movie pages with no challenge.

The owner chose to solve both halves:

1. Route r18.dev requests through FlareSolverr when a FlareSolverr URL is
   configured, so the existing R18 provider works again.
2. Add a Javdatabase movie provider as a second, Cloudflare-free source.

## Goals

- R18 metadata works again when a FlareSolverr instance is available.
- A clear log line explains the Cloudflare block when FlareSolverr is not
  configured, instead of a silent empty result.
- Javdatabase provides movie metadata (title, studio, genres, actresses,
  release date, cover) for codes such as `NKKD-119` and `SSIS-064`.
- Both providers coexist and appear in the existing provider list; actual
  enablement is controlled by Jellyfin's own library metadata settings.
- No new runtime DLLs are shipped beyond what already exists (AngleSharp).

## Non-goals

- Bypassing Cloudflare ourselves (no headless browser, no challenge
  solver, no cookie harvesting inside the plugin).
- Scraping r18.dev's database dumps or building an offline index.
- A Javdatabase person/actress provider (existing actress providers still
  enrich people by name).
- Making the in-plugin provider enable/order list actually gate providers.
  It is written by the config page but read nowhere today; changing that
  touches every provider and is a separate workstream.
- Fixing the pre-existing config-page JavaScript defects (`foreach`,
  undefined `kind`, `location.reload()` on toggle). Fields we add follow
  the same save/load pattern as the existing ones.
- Rewriting the R18 data model or its normalization rules.

## Anti-goals

- Shipping a plugin that silently returns empty results when blocked.
- Bundling FlareSolverrSharp/Polly into the plugin package just to make one
  HTTP call.
- Making FlareSolverr mandatory: users without it must still get
  Javdatabase metadata.

## Constraints

- Targets Jellyfin 12.4 / .NET 10 (`net10.0`).
- Provider discovery is automatic; there is no service registrator to
  update. New `IRemoteMetadataProvider`, `IExternalId` and
  `IRemoteImageProvider` implementations in the plugin assembly are
  discovered the same way `R18Provider` is.
- Config travels through `PluginConfiguration` (Jellyfin XML-serialized) and
  `config_page.html`.
- The existing R18 live-network tests already fail against Cloudflare;
  they are not a gate for this work.

## Approaches considered

### FlareSolverr integration

**A. Use FlareSolverrSharp's `ClearanceHandler`.**
A delegating handler that solves challenges transparently. Least code, but
`FlareSolverrSharp.dll` and its Polly dependency would have to be added to
the plugin ZIP, the library is old (3.0.7), and it hides what happened when
a solve fails.

**B. Small in-repo `FlareSolverrClient`. (chosen)**
POST `{"cmd":"request.get","url":...}` to `{url}/v1`, read
`solution.response`. No additional DLLs, explicit logging, and the same
client can serve both R18 calls. The owner picked this.

### Javdatabase lookup

**A. Search page then detail page.**
`/search/{code}` returns candidates; then fetch each detail page. More
requests, and the search page duplicates what the detail URL already
resolves.

**B. Detail page only. (chosen)**
`/movies/{lowercase-code}/` returns 200 for a known code and 404 for an
unknown one. One request gives both existence and all metadata.

## Design

### Configuration

Add to `PluginConfiguration`:

```csharp
public string FlareSolverrUrl { get; set; } = string.Empty;
```

`config_page.html` gets a text input (`flareSolverrUrl`, `is="emby-input"`)
bound on load and included in the saved config. Empty means "direct
requests only". Example value: `http://flaresolverr:8191`.

### FlareSolverrClient (`JellyfinJav/Api/FlareSolverrClient.cs`)

```
Task<string?> GetAsync(string url, CancellationToken token)
```

- Returns `null` when `FlareSolverrUrl` is empty or whitespace.
- POSTs to `{base}/v1` with JSON
  `{"cmd":"request.get","url":"<url>","maxTimeout":60000}`.
- Parses `status`, `message` and `solution.response`. Returns the response
  string only when `status == "ok"` and the response is non-empty.
- Uses a static `HttpClient` with a 90 second timeout (FlareSolverr's own
  solve can take most of a minute).
- Catches `HttpRequestException`, `TaskCanceledException` and JSON errors;
  logs a `[JellyfinJav] FlareSolverr - ...` line via the supplied
  `ILogger?` and returns `null`.

Static helpers `BuildRequestJson(string url)` and
`ParseResponse(string json)` are public so they can be unit tested without
a server.

### R18Client changes

- `Search(string code, ILogger? logger = null)` and
  `LoadVideo(string id, ILogger? logger = null)` (and
  `SearchFirst`, which forwards the logger).
- Fetch helper: if `FlareSolverrUrl` is configured, call
  `FlareSolverrClient.GetAsync(url)`; otherwise use the existing direct
  `HttpClient` request.
- If FlareSolverr is configured but fails (server down, timeout,
  `status != ok`), do not retry directly: log the failure and return
  empty/null. A direct retry would only add latency before the same
  Cloudflare 403.
- Direct-mode response handling:
  - 403/503 (Cloudflare): log once per call
    `r18.dev blocked the request (HTTP 403, Cloudflare challenge). Configure the FlareSolverr URL in the plugin settings.`
    and return empty/null.
  - Other non-success: log the status code and return empty/null.
- Wrap `JObject.Parse` and field extraction in try/catch; a malformed or
  challenge HTML body logs and returns empty/null instead of throwing.
- Keep the existing browser-like headers for direct requests.
- No change to the public data model (`Video`, `VideoResult`).

`R18Provider` passes its logger into these calls.

### Javdatabase

**`JellyfinJav/Api/JavdatabaseClient.cs`**

```
Task<Video?> LoadVideo(string code, CancellationToken token)
static Video? ParseDetail(string html, string code)   // testable
```

- Normalizes the code: trim, upper-case for display, lower-case for the URL
  (`NKKD-119` -> `https://www.javdatabase.com/movies/nkkd-119/`).
- Sends a browser User-Agent. 404 returns `null`.
- Parses with AngleSharp (already shipped):
  - Title, DVD ID, Content ID, Release Date, Studio, Genre(s),
    Idol(s)/Actress(es) from the `p.mb-1` rows whose `<b>` label matches.
  - Actresses/genres/studio from the anchors inside those rows.
  - Cover from `#poster-container img[src]`, falling back to `og:image`.
- Maps to the existing `Video` struct: `Id` = DVD ID (e.g. `NKKD-119`),
  `Code` = DVD ID, `Title`, `Actresses`, `Genres`, `Studio`,
  `Cover`, `BoxArt` = null, `ReleaseDate` parsed as `yyyy-MM-dd`.
- The stored provider id is the DVD ID. javdatabase routes are
  case-insensitive (verified: `/movies/NKKD-119/` returns 200), so the
  external id template can interpolate it verbatim.

**`JellyfinJav/Providers/Javdatabase/JavdatabaseProvider.cs`**

- `IRemoteMetadataProvider<Movie, MovieInfo>, IHasOrder`
- `Name => "Javdatabase"`, `Order => 100` (R18 stays at 99).
- `GetSearchResults`: extract the code with
  `Utility.ExtractCodeFromFilename(info.Name)`; fetch the detail page; on
  success return one `RemoteSearchResult` with `Name = video.Code`,
  `ProviderIds = { ["Javdatabase"] = video.Id }`, `ImageUrl = cover`.
- `GetMetadata`: same lookup, then return `MetadataResult<Movie>` with
  `Item.OriginalTitle = info.Name`, `Item.Name` via
  `Utility.CreateVideoDisplayName`, `PremiereDate`, `ProviderIds`,
  `Studios`, `Genres`, `People` as `PersonInfo` actors, `RemoteImages` with
  the cover, and `HasMetadata = true`.
- Actress names go through the same `ActressNameOrder` normalization as
  `R18Provider`: javdatabase lists them first-last, so `LastFirst` reverses
  the tokens to match the setting.
- `GetImageResponse`: pass-through `HttpClient.GetAsync(url)`.

**`JellyfinJav/Providers/Javdatabase/JavdatabaseExternalId.cs`**

- `ProviderName`/`Key` = `Javdatabase`, `Type = ExternalIdMediaType.Movie`,
  `UrlFormatString = "https://www.javdatabase.com/movies/{0}/"`,
  `Supports(item) => item is Movie`.

**`JellyfinJav/Providers/Javdatabase/JavdatabaseImageProvider.cs`**

- `IRemoteImageProvider, IHasOrder`: resolves the stored `Javdatabase`
  provider id, loads the detail page, returns the cover as
  `ImageType.Primary`. Empty collection when the id or cover is missing.

### Provider catalog

- `ProviderConfig.Initialize`: add `Javdatabase` (enabled) after `R18` in
  the video defaults.
- `config_page.html` catalog: add
  `{ key: 'Javdatabase', display: 'Javdatabase', description: 'English title, studio, genres, actresses, release date, cover' }`.

### Tests (`Tests/`)

- `JavdatabaseClientTest`: `ParseDetail` against a small HTML fixture
  (title/studio/genres/actresses/date/cover), and a 404-shaped/empty page
  returning `null`.
- `FlareSolverrClientTest`: `BuildRequestJson` shape and
  `ParseResponse` for ok/error/malformed payloads.
- Existing live R18 tests are left untouched; they will pass only when
  r18.dev is reachable or FlareSolverr is configured.

### Packaging

No new runtime dependencies. AngleSharp is already copied by
`package.py`. `FlareSolverrSharp` remains an unused compile-time reference
and is not shipped.

## What is left to the builder

- Exact AngleSharp selectors and null handling for javdatabase pages that
  miss a field (e.g. no actresses, no cover).
- FlareSolverr error-message wording and log levels.
- Whether to share a single `HttpClient` across the new clients.
- Test fixture content.

## My calls (made while writing this, open to correction)

- FlareSolverr stays optional; empty URL means direct requests.
- A configured-but-failing FlareSolverr fails fast; no direct retry.
- Javdatabase provider is enabled by default and ordered after R18.
- Javdatabase provider id is the DVD ID, not the content id.
- Javdatabase actress names follow `ActressNameOrder`, like R18.
- The in-plugin provider list stays informational; Jellyfin's library
  settings control which providers actually run.
- No separate Javdatabase person provider.
- The pre-existing config-page JS bugs are out of scope.
