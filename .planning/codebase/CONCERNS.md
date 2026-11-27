---
last_mapped_commit: 127e42a7db96addaecc07ced5e91c0a2d83afe59
last_mapped_at: 2026-11-27
---
<!-- refreshed: 2026-11-27 -->
# Codebase Concerns

**Analysis Date:** 2026-11-27

## Executive Summary

The repository is mid-retarget from Jellyfin 10.10 / `net80` to Jellyfin 12.4 / `net10.0` and is currently **not buildable**: `JellyfinJav/Api/AsianscreensClient.cs` has been emptied (217 lines deleted, uncommitted) while two providers still reference `Api.AsianscreensClient`. Beyond that, the retarget dropped the `config_page.html` embedded resource and the `AssemblyVersion`, which breaks the plugin UI and `package.py`. Packaging, Docker, CI, and the published `manifest.json` all still describe the old 10.10/.NET 5 world.

Severity ordering used below: **Blocking** → **High** → **Medium** → **Low**.

## Tech Debt

**Empty `AsianscreensClient.cs` breaks compilation (Blocking):**
- Issue: `JellyfinJav/Api/AsianscreensClient.cs` is 0 bytes in the working tree (`git status` shows `M JellyfinJav/Api/AsianscreensClient.cs`, diff `217 ---`). The class is still instantiated at `JellyfinJav/Providers/Asianscreens/AsianscreensPersonProvider.cs:17` and `JellyfinJav/Providers/Asianscreens/AsianscreensPersonImageProvider.cs:17` (`new Api.AsianscreensClient()`).
- Impact: `CS0246` (type not found) — the plugin and test projects cannot compile. The AsianScreens provider is entirely non-functional until the class is restored or the providers are removed.
- Fix approach: Restore the file from git (`git show HEAD:JellyfinJav/Api/AsianscreensClient.cs`), or intentionally delete the AsianScreens providers + `AsianscreensExternalId` and remove the `Asianscreens` config surface. Do not leave a 0-byte placeholder.

**`config_page.html` no longer embedded (High):**
- Issue: `HEAD` `JellyfinJav/JellyfinJav.csproj` contained `<EmbeddedResource Include="config_page.html" />`; the working-tree csproj has no `EmbeddedResource` item at all. `JellyfinJav/Plugin.cs:39` still returns `EmbeddedResourcePath = "JellyfinJav.config_page.html"`.
- Impact: `IHasWebPages` advertises a resource that does not exist; the plugin settings page fails to load in the dashboard. Plugin config can then only be changed by editing XML.
- Fix approach: Re-add `<ItemGroup><EmbeddedResource Include="config_page.html" /></ItemGroup>` to `JellyfinJav/JellyfinJav.csproj` (plus `<None Remove="config_page.html" />` to avoid double-item warnings).

**Version metadata removed, `package.py` cannot run (High):**
- Issue: `package.py:12` does `tree.find("./PropertyGroup/AssemblyVersion").text` and `package.py:13` reads `Version` off the `Jellyfin.Controller` `PackageReference`. The retargeted `JellyfinJav/JellyfinJav.csproj` has neither `<AssemblyVersion>` nor a `Version` attribute (versions moved to `Directory.Packages.props`).
- Impact: `AttributeError: 'NoneType' object has no attribute 'text'` / `KeyError: 'Version'` — release packaging and `manifest.json` bumping are dead. No new version can ship.
- Fix approach: Either restore `<AssemblyVersion>2026.11.27</AssemblyVersion>` / `<FileVersion>` in the csproj (the design doc at `docs/superpowers/specs/2026-11-27-jellyfin-12.4-design.md:56` specifies this), or rewrite `package.py` to parse `Directory.Packages.props` and a dedicated version property.

**`package.py` output paths and regex are stale (High):**
- Issue: `package.py:40` copies `JellyfinJav/bin/Release/net80/JellyfinJav.dll` (actual output is `net10.0`), `package.py:41` copies AngleSharp `1.1.2` from the NuGet cache (central version is `0.25.0`), and `package.py:14` uses `re.sub(r"-w+", "", ...)` which should be `-\w+`.
- Impact: packaging fails with `FileNotFoundError` even after the version parse is fixed; release zips would contain the wrong AngleSharp.
- Fix approach: Derive the TFM from the csproj (`net10.0`), read the AngleSharp version from `Directory.Packages.props`, and fix the regex to `-\w+`. Better: use `dotnet publish` output and stop hard-coding NuGet cache paths.

**`progress.md` documents fixes that are not in the code (High):**
- Issue: `progress.md:50-97` claims seven fixes are complete. Several are false in the current tree: `CensoredWords` still exists at `JellyfinJav/Api/R18Client.cs:24-60`; static `HttpClient` fields still exist at `JellyfinJav/Api/R18Client.cs:62`, `JellyfinJav/Api/WarashiClient.cs:16`, `JellyfinJav/Providers/R18/R18Provider.cs:22`, `JellyfinJav/Providers/R18/R18ImageProvider.cs:18`; `Path.GetRandomFileName()` is still used at `JellyfinJav/Providers/Utility.cs:95`; the vacuous test `Assert.That(result, Is.EqualTo(result))` is still at `Tests/R18ClientTest.cs:56`; `TestSearchMany` still asserts the literal string `"null"` at `Tests/R18ClientTest.cs:20`. There is also no `Plugin.Dispose()` hook that the file claims exists.
- Impact: Future agents/contributors will trust a false status report and skip real work, or "re-fix" already-changed code.
- Fix approach: Treat `progress.md` as untrusted; either delete it or rewrite it from actual `git diff`/build output. Do not use it as a source of truth.

**`CLAUDE.md` and `README.md` describe the pre-retarget stack (Medium):**
- Issue: `CLAUDE.md:8-13` says `net80`, Jellyfin 10.10.7, AngleSharp 1.1.2, and "`Providers/Javtrailers/**` excluded in the csproj"; the real csproj is `net10.0`, Jellyfin 12.0.0, AngleSharp 0.25.0, and has no `Javtrailers` folder or exclusion. `README.md:30` still requires ".NET 5.0" and `README.md:34` points at `localhost:8096` while compose exposes `8896`.
- Impact: Wrong setup instructions; new contributors install an unusable SDK and cannot reproduce the build.
- Fix approach: Update both files after the build is green; pin the documented SDK to .NET 10 and the Jellyfin image to `12.4`.

**No `global.json` SDK pin (Medium):**
- Issue: There is no `global.json` at the repo root (only a committed `dotnet-install.ps1` bootstrap script). A local `dotnet build` here fails with `NETSDK1045: The current .NET SDK does not support targeting .NET 10.0` because the machine resolves SDK 6.0.428.
- Impact: Builds are environment-dependent; contributors silently build with the wrong SDK or fail.
- Fix approach: Add `global.json` with `{"sdk": {"version": "10.0.x", "rollForward": "latestFeature"}}` and document `dotnet-install.ps1` usage.

**Dead and undeclared dependencies (Medium):**
- Issue: `FlareSolverrSharp` is referenced at `JellyfinJav/JellyfinJav.csproj:16` but never used anywhere in the source. `System.Text.RegularExpressions` (`JellyfinJav.csproj:20`) and `System.Net.Http` (`Directory.Packages.props:17`) are legacy facades that are unnecessary on `net10.0`. Conversely, `Newtonsoft.Json` is used at `JellyfinJav/Api/R18Client.cs:9-10` but is not declared in `Directory.Packages.props` — it resolves only transitively through `Jellyfin.Controller`.
- Impact: Unused packages inflate the plugin zip and dependency-conflict surface; the undeclared Newtonsoft dependency can vanish on a Jellyfin package bump.
- Fix approach: Remove `FlareSolverrSharp`, `System.Text.RegularExpressions`, and `System.Net.Http`; add an explicit `Newtonsoft.Json` `PackageVersion` (or migrate R18 JSON parsing to `System.Text.Json`, which is already imported but unused at `R18Client.cs:17`).

**Dead code inside `R18Client` (Low):**
- Issue: `CensoredWords` (`JellyfinJav/Api/R18Client.cs:24-60`), the static `HttpClient`/`IBrowsingContext` fields (`:62-63`), `NormalizeActress` (`:178`), and `NotSaleGenre` (`:210`) are unused. `Search` and `LoadVideo` also allocate a local `HttpClient` and `BrowsingContext` per call (`:71-72`, `:126-127`) that are never used or disposed.
- Impact: Confusing code, wasted AngleSharp context allocations, and warnings-as-noise.
- Fix approach: Delete unused members; use one shared `HttpClient` (or `IHttpClientFactory`) and remove the per-call `BrowsingContext` allocations.

## Known Bugs

**Cover crop crashes on non-Windows hosts (High):**
- Symptoms: R18 primary-image fetch throws `PlatformNotSupportedException` on Linux/macOS, so covers never load in the standard `jellyfin/jellyfin` Docker image.
- Files: `JellyfinJav/Providers/Utility.cs:77-104` (`new Bitmap(imageStream)` at `:81`, `System.Drawing.Common` at `JellyfinJav/JellyfinJav.csproj:19`).
- Trigger: Any R18 image download on a non-Windows host (.NET 7+ removed Unix support for `System.Drawing.Common`).
- Workaround: None in code. The design doc explicitly deferred this (`docs/superpowers/specs/2026-11-27-jellyfin-12.4-design.md:24`), so it is a known, unfixed defect.
- Fix approach: Replace with SkiaSharp/ImageSharp, or drop the crop and use the `ps.jpg` box-art URL that `R18Client.LoadVideo` already derives at `JellyfinJav/Api/R18Client.cs:155`.

**Filename code extraction never returns null and misses non-hyphenated codes (High):**
- Symptoms: `ABP200.mkv` / `abp200.mkv` (documented as supported in `README.md:19-22`) are not recognized; the full filename is sent to r18.dev as the "code", producing empty results and slow failed refreshes.
- Files: `JellyfinJav/Providers/Utility.cs:43-58` (regex `([A-Za-z]+)-(\d+)` at `:45`, returns `filename` at `:58`), consumed at `JellyfinJav/Providers/R18/R18Provider.cs:61-66` where `if (code is null)` can never be true.
- Trigger: Any file whose name lacks `LETTERS-DIGITS` with a hyphen.
- Fix approach: Make the no-match path return `null` (the signature already says `string?`), add an optional-hyphen pattern (`([A-Za-z]+)-?\s?(\d+)`), and keep the "is null" guard meaningful.

**r18.dev JSON parsing throws instead of returning "not found" (High):**
- Symptoms: A missing `label_name_en`, `jacket_full_url`, or `release_date` field causes `NullReferenceException`, `ArgumentNullException`, or `FormatException` inside metadata refresh instead of a clean "no metadata" result.
- Files: `JellyfinJav/Api/R18Client.cs:145-157` (`json["label_name_en"].ToString()`, `json["jacket_full_url"].ToString()`, `DateTime.ParseExact(dateString, "yyyy-MM-dd", null)`), and `:86-92` (`jsonObject["content_id"].ToString()`, `new Uri(large2Url)`) in `Search`.
- Trigger: Titles with no studio/label, no jacket, no release date, or a non-`yyyy-MM-dd` date (the live test data at `Tests/R18ClientTest.cs:71,90` already uses `7/12/2019` and `2019-07-2` formats).
- Fix approach: Use `json.Value<string>("...")` / `TryGetValue`, parse dates with `DateTime.TryParse`, and return `null` on any missing required field.

**`Utility.CreateVideoDisplayName` throws when config is unavailable (Medium):**
- Symptoms: `Exception("Impossible to reach.")` surfaces during metadata refresh if `Plugin.Instance` is null (e.g., provider exercised in tests or during host shutdown) or `VideoDisplayName` holds an unexpected value.
- Files: `JellyfinJav/Providers/Utility.cs:64-72`.
- Trigger: Null `Plugin.Instance`, or deserialized config with an out-of-range enum.
- Fix approach: Default to `video.Title` on null config and replace the generic `Exception` with a documented fallback; never throw from a metadata provider.

**`Video` / `Actress` hash codes are wrong and violate the equality contract (Medium):**
- Symptoms: Two equal `Video`/`Actress` values can have different hash codes, breaking dictionary/set usage.
- Files: `JellyfinJav/Api/Video.cs:109-120` and `JellyfinJav/Api/Actress.cs:80-87`. Because `??` has lower precedence than `^`, `this.Studio?.GetHashCode() ?? 0 ^ this.BoxArt?...` parses as `Studio ?? (0 ^ ...)` — when `Studio` is non-null the remaining fields are ignored. `Actresses.GetHashCode()` / `Genres.GetHashCode()` use reference identity while `==` uses `SequenceEqual` (`Video.cs:77-78`).
- Trigger: Any hash-based collection or NUnit `Is.EqualTo` on these structs.
- Fix approach: Use `HashCode.Combine(...)` over scalar fields and order-independent content hashes (or exclude collection fields from hashing), and add `IEquatable<T>`.

**`Video` / `Actress` default values are unsafe (Medium):**
- Symptoms: `default(Video)` has `null` `Actresses`/`Genres`/`Id`; `ToString()` (`Video.cs:95-106`, `Actress.cs:66-77`) and `==` (`Video.cs:72-83`) then throw `NullReferenceException`.
- Files: `JellyfinJav/Api/Video.cs`, `JellyfinJav/Api/Actress.cs`.
- Trigger: `default`, `FirstOrDefault()` on an empty sequence, deserialization, or partial construction.
- Fix approach: Convert to classes with constructor validation, or guard all members against null and use `Array.Empty<string>()` defaults.

**`R18ImageProvider` always returns a URL even when every probe fails (Medium):**
- Symptoms: Jellyfin downloads a 404 HTML page as a movie cover.
- Files: `JellyfinJav/Providers/R18/R18ImageProvider.cs:48-60`. When `GetValidImageUrl` returns null, the code assigns the first candidate anyway (`:53`), making the probe pointless; the second null check at `:56-60` is unreachable.
- Trigger: Any video id whose cover does not exist on dmm.
- Fix approach: Return `Array.Empty<RemoteImageInfo>()` when the probe fails, or delete the probe entirely and return all candidate URLs for Jellyfin to try.

**Actress toggle is not wired to anything (Medium):**
- Symptoms: Unchecking "Enable Actresses" in the plugin UI has no effect; actresses are always fetched.
- Files: `JellyfinJav/PluginConfiguration.cs:35` defines `EnableActresses`; `JellyfinJav/config_page.html:33` reads/writes it; no production code reads it (grep finds only those two sites). `JellyfinJav/Providers/R18/R18Provider.cs:142-163` adds actresses unconditionally.
- Fix approach: Gate `AddActressesToPeople` on `Plugin.Instance?.Configuration.EnableActresses == true`, or remove the option.

## Security Considerations

**Scrapers use plaintext HTTP (High):**
- Risk: Actress searches and profile fetches are readable/modifiable in transit; a MITM can inject arbitrary names, birthdates, and image URLs into the library.
- Files: `JellyfinJav/Api/WarashiClient.cs:32`, `:73`, `:97`, `:178` (all `http://warashi-asian-pornstars.fr`).
- Current mitigation: None.
- Recommendations: Switch to `https://` (the host supports it), and reject non-HTTPS image URLs before handing them to Jellyfin.

**Unbounded image decode in `CropThumb` (Medium):**
- Risk: A malicious or corrupt cover URL can cause a memory-exhaustion / decompression-bomb DoS during metadata refresh; the whole image is decoded into a `Bitmap` with no size cap.
- Files: `JellyfinJav/Providers/Utility.cs:79-92`.
- Current mitigation: None (no `Content-Length` check, no pixel limit).
- Recommendations: Validate `Content-Length`, cap decoded dimensions, and stream-copy instead of re-encoding when cropping is unnecessary.

**Provider-controlled URLs are fetched without validation (Medium):**
- Risk: `GetImageResponse(string url, ...)` fetches whatever URL Jellyfin passes, including internal/loopback addresses, so a tampered provider id or image URL becomes an SSRF vector.
- Files: `JellyfinJav/Providers/R18/R18Provider.cs:127-130`, `JellyfinJav/Providers/R18/R18ImageProvider.cs:74-79`, `JellyfinJav/Providers/Warashi/WarashiPersonImageProvider.cs:49-52`, `JellyfinJav/Providers/Asianscreens/AsianscreensPersonImageProvider.cs:49-52`.
- Current mitigation: None.
- Recommendations: Allowlist hosts (`r18.dev`, `dmm.co.jp`, `awsimgsrc.dmm.com`, `warashi-asian-pornstars.fr`, `asianscreens.com`) before issuing the request.

**Unsanitized identifiers interpolated into upstream URLs (Low):**
- Risk: `info.ProviderIds["R18"]` / `"Warashi"` are user-editable in Jellyfin; interpolating them into URL paths (`JellyfinJav/Api/R18Client.cs:135`, `JellyfinJav/Api/WarashiClient.cs:97`, `JellyfinJav/Api/AsianscreensClient` restored version) allows query/path injection against the scrape target.
- Current mitigation: None.
- Recommendations: Validate ids against `^[A-Za-z0-9_\-/]+$` and URL-encode.

**Verbose adult-content logging at Information level (Low):**
- Risk: Full `Video` structs (titles, actress names) are written to Jellyfin logs at `LogInformation`, which users commonly share in support threads.
- Files: `JellyfinJav/Providers/R18/R18Provider.cs:51`, `:57`, `:69`, `:74`, `:78`, `:105`, `:111`, `:148`.
- Current mitigation: None.
- Recommendations: Use `LogDebug` for payloads and `LogInformation` only for counts/ids; use structured logging (`logger.LogInformation("... {Code}", code)`) instead of concatenation.

## Performance Bottlenecks

**New `HttpClient` per request / per candidate URL (High):**
- Problem: Socket exhaustion and TIME_WAIT buildup under library-wide refreshes.
- Files: `JellyfinJav/Api/R18Client.cs:71`, `:126`; `JellyfinJav/Providers/R18/R18ImageProvider.cs:96` (inside the candidate loop, up to 3 clients per image). The static clients at `R18Client.cs:62`, `WarashiClient.cs:16`, `R18Provider.cs:22`, `R18ImageProvider.cs:18`, `AsianscreensPersonProvider.cs:16` are the opposite problem: process-lifetime clients that ignore DNS changes and never set `Timeout`.
- Improvement path: Inject `IHttpClientFactory` (available in the Jellyfin host), set explicit `Timeout`, and reuse one named client.

**No cancellation support in any scraper (High):**
- Problem: Jellyfin passes a `CancellationToken` to every provider method, but `R18Client`, `WarashiClient`, and `AsianscreensClient` accept none. A library scan cannot be cancelled; a hung upstream request blocks for the default 100-second timeout, serially per item.
- Files: `JellyfinJav/Providers/R18/R18Provider.cs:107` (calls `R18Client.Search` without the token), `:56`, `:68`; `JellyfinJav/Providers/Warashi/WarashiPersonProvider.cs:33`, `:53`, `:57`; `JellyfinJav/Providers/Asianscreens/AsianscreensPersonProvider.cs:33`, `:53`, `:57`.
- Improvement path: Thread `CancellationToken` through every client method into `HttpClient.GetAsync/PostAsync` and `ConfigureAwait`.

**Redundant upstream requests (Medium):**
- Problem: `WarashiClient.SearchFirst` performs a search POST, then `LoadActress` performs a second GET; `WarashiClient.Search` duplicates the entire POST body already present in `SearchFirst`. `R18Client.SearchFirst` does a search GET plus a detail GET. There is no caching between the search result and the metadata fetch.
- Files: `JellyfinJav/Api/WarashiClient.cs:22-84`, `JellyfinJav/Api/R18Client.cs:68-119`.
- Improvement path: Extract the shared POST, return the full record from search when available, and add a short-lived in-memory cache keyed by code/name.

**Synchronous full-library query during metadata refresh (Medium):**
- Problem: `libraryManager.GetItemList(new InternalItemsQuery { Name = info.Name })` runs a blocking library query for every item refresh, then takes `FirstOrDefault()`.
- Files: `JellyfinJav/Providers/Utility.cs:24-38`, called at `JellyfinJav/Providers/R18/R18Provider.cs:48`.
- Improvement path: Use the item's own `OriginalTitle`/`Path` from `MovieInfo` first; only fall back to the library query when necessary, and scope it by `IncludeItemTypes`.

**Hard-coded crop geometry (Low):**
- Problem: `CropThumb` assumes a 421-px left offset and a 379×538 front panel; any other cover aspect ratio produces a blank or mis-cropped image, and every image is re-encoded.
- Files: `JellyfinJav/Providers/Utility.cs:82-92`.
- Improvement path: Crop relative to `originalImageBitmap.Width/Height`, or use the pre-cropped `ps.jpg` URL.

## Fragile Areas

**`R18Client` scraping against an undocumented JSON endpoint:**
- Files: `JellyfinJav/Api/R18Client.cs:80`, `:135`.
- Why fragile: It depends on `r18.dev`'s private `/json` suffix endpoints and on exact key names; any site change breaks metadata silently (empty list) or with an unhandled exception. Manual `Host`/`Accept-Encoding: deflate` headers (`:74-78`, `:129-133`) are set without enabling automatic decompression, so a gzip/deflate response can produce unparsable JSON.
- Safe modification: Wrap parsing in a single helper that returns `null` on any structural surprise; add captured-JSON fixtures before changing the parser.
- Test coverage: Only live-network tests exist (`Tests/R18ClientTest.cs`); no offline fixtures.

**Static shared `IBrowsingContext` in `WarashiClient`:**
- Files: `JellyfinJav/Api/WarashiClient.cs:16-17`, used at `:34`, `:75`, `:112`.
- Why fragile: One `BrowsingContext` is reused across concurrent metadata refreshes with no synchronization, and each `OpenAsync` document is never disposed. Concurrent scans can interleave and leak DOM documents.
- Safe modification: Create a context per parse (cheap relative to the HTTP call) or serialize access; dispose documents.
- Test coverage: None for `WarashiClient`.

**Global mutable `Plugin.Instance` used inside static helpers:**
- Files: `JellyfinJav/Plugin.cs:19-23`, read at `JellyfinJav/Providers/Utility.cs:66` and `JellyfinJav/Providers/R18/R18Provider.cs:134`.
- Why fragile: Behavior depends on plugin initialization order and cannot be unit-tested without a live host; it also couples `Utility` to `Plugin`.
- Safe modification: Pass configuration (or a config accessor) into providers/helpers instead of reading the singleton.
- Test coverage: No test constructs `PluginConfiguration` at all.

**Duplicate provider logic across AsianScreens and Warashi:**
- Files: `JellyfinJav/Providers/Asianscreens/AsianscreensPersonProvider.cs` vs `JellyfinJav/Providers/Warashi/WarashiPersonProvider.cs` (near-identical), and their image providers.
- Why fragile: Fixes must be applied twice; the `Overview = "\u200B"` refresh-suppression hack (`AsianscreensPersonProvider.cs:75-77`, `WarashiPersonProvider.cs:75-77`) depends on undocumented Jellyfin refresh behavior and will silently stop working.
- Safe modification: Extract a shared person-provider base; verify the zero-width-space workaround against the target Jellyfin 12.4 build before relying on it.
- Test coverage: None.

## Scaling Limits

**Scraping throughput:**
- Current capacity: One unthrottled HTTP round-trip (plus 1-3 image probes) per metadata item, with no concurrency cap, retry, or backoff.
- Limit: Large libraries trigger bursty traffic that invites rate limiting or IP blocking from r18.dev / warashi / asianscreens; each blocked request costs a full timeout.
- Scaling path: Add a shared `SemaphoreSlim` throttle, retry with jittered backoff on 429/5xx, and a small result cache.

**Temp-file growth:**
- Current capacity: Every cropped cover writes a new file under `Path.GetTempPath()` (`JellyfinJav/Providers/Utility.cs:95`) and never deletes it.
- Limit: Unbounded disk growth proportional to the number of image fetches (one per refresh attempt).
- Scaling path: Write to a `MemoryStream`, or delete the temp file in a `finally`/`using`.

## Dependencies at Risk

**`System.Drawing.Common` 10.0.0:**
- Risk: Windows-only on modern .NET; throws `PlatformNotSupportedException` on the Linux Docker image that Jellyfin ships.
- Impact: All R18 cover art breaks on the primary deployment target (`JellyfinJav/Providers/R18/R18ImageProvider.cs:77`).
- Migration plan: SkiaSharp or SixLabors.ImageSharp (Jellyfin already ships SkiaSharp), or remove cropping entirely and use the `ps.jpg` variant.

**`FlareSolverrSharp` 1.0.463:**
- Risk: Unused, unmaintained-looking dependency that adds transitive surface and a plugin-zip payload.
- Impact: No runtime benefit; potential assembly-load conflicts in the Jellyfin host.
- Migration plan: Remove the reference from `JellyfinJav/JellyfinJav.csproj:16` and `Directory.Packages.props:8`.

**`AngleSharp` 0.25.0:**
- Risk: Very old 0.x line pinned in `Directory.Packages.props:7` while the design doc references 1.1.2; the HTML parsing APIs in use (`BrowsingContext`, `QuerySelectorAll`) differ between lines, so an upgrade is not drop-in.
- Impact: Security/bug fixes in AngleSharp 1.x are unavailable; the packaging script and compose file still assume 1.1.2, so shipped zips and local dev diverge.
- Migration plan: Upgrade to AngleSharp 1.x, update the two `IBrowsingContext` usages, and align `package.py`/compose paths.

**Undeclared `Newtonsoft.Json`:**
- Risk: Only available transitively via `Jellyfin.Controller` 12.0.0; a future host bump could remove it.
- Impact: `JellyfinJav/Api/R18Client.cs` fails to compile.
- Migration plan: Declare `Newtonsoft.Json` explicitly or port the two `JObject.Parse` sites to `System.Text.Json`.

## Missing Critical Features

**No offline/unit tests for parsers and models:**
- Problem: The only test file (`Tests/R18ClientTest.cs`) hits live `r18.dev`; there are zero tests for `Utility.ExtractCodeFromFilename`, `Utility.CreateVideoDisplayName`, `Video`/`Actress` equality, `R18Client` JSON parsing, or any provider. No HTTP mocks or captured fixtures exist.
- Blocks: Safe refactoring of the scrapers, and any confidence that the retarget preserved behavior.

**No release path for Jellyfin 12.4:**
- Problem: `manifest.json` contains only `targetAbi` values up to `10.10.7.0` (e.g. `manifest.json:13`, `:21`) and version `2025.05.17`; there is no 12.4 row. The design doc requires a `12.4.0.0` entry (`docs/superpowers/specs/2026-11-27-jellyfin-12.4-design.md:14`).
- Blocks: Users on Jellyfin 12.4 cannot install or update the plugin from the catalog.

**Dev container cannot load the plugin:**
- Problem: `docker-compose.yml:5` uses `jellyfin/jellyfin:latest` (not 12.4), `:9` mounts `bin/Debug/net50/JellyfinJav.dll` (does not exist), and `:10` mounts AngleSharp `0.14.0` (not the referenced 0.25.0). `build.sh:5` creates `./docker-config/plugins`, which the compose file never mounts.
- Blocks: End-to-end verification of metadata and image fetching in the target host.

## Test Coverage Gaps

**Scraper parsing and error paths:**
- What's not tested: Missing JSON keys, malformed dates, empty search results, non-hyphenated filenames, HTTP failures/timeouts.
- Files: `JellyfinJav/Api/R18Client.cs`, `JellyfinJav/Api/WarashiClient.cs`, `JellyfinJav/Api/AsianscreensClient.cs`.
- Risk: The exact crashes described above ship unnoticed.
- Priority: High.

**`Utility` helpers:**
- What's not tested: `ExtractCodeFromFilename` (documented filename variants in `README.md:19-22`), `CreateVideoDisplayName` config switch, `GetVideoOriginalTitle` fallbacks.
- Files: `JellyfinJav/Providers/Utility.cs`.
- Risk: Silent metadata-matching regressions across the whole library.
- Priority: High.

**Existing tests are unreliable:**
- What's not tested: Anything deterministic. `Tests/R18ClientTest.cs:20` asserts `Id == "null"` (encoding a scraper bug as expected behavior), `:45-47` searches `START-357` but compares against MUDR-255 expected data, `:56` is a tautology (`Is.EqualTo(result)`), and `:71`/`:90` use ambiguous date strings.
- Files: `Tests/R18ClientTest.cs`.
- Risk: A green suite means nothing; the suite also fails offline.
- Priority: High — replace with fixture-driven tests and mark live tests `[Explicit]`.

**Provider metadata mapping:**
- What's not tested: `R18Provider.GetMetadata` person/genre/studio mapping, `EnableActresses` behavior, `Order` precedence, `GetSearchResults` empty handling.
- Files: `JellyfinJav/Providers/R18/R18Provider.cs`, `JellyfinJav/Providers/R18/R18ImageProvider.cs`.
- Risk: Regressions in the retarget go undetected until users report missing metadata.
- Priority: Medium.

## CI/CD and Build Configuration

**CI cannot build the project (High):**
- Files: `.github/workflows/dotnetcore.yml:18` (`dotnet-version: 5.0.x`), `:20` (restore only in `Tests`), `:21` (`dotnet test`).
- Issue: The project targets `net10.0`; SDK 5 cannot restore or build it. The workflow also never builds `JellyfinJav/JellyfinJav.csproj` directly and never runs `dotnet build` on the solution, so packaging regressions are invisible.
- Fix approach: Use `dotnet-version: '10.0.x'`, run `dotnet build JellyfinJav.sln`, and add a `dotnet publish` + `python package.py --dry-run` smoke step.

**No lint/analyzer enforcement in the plugin project:**
- Files: `JellyfinJav/JellyfinJav.csproj:10-11` (`TreatWarningsAsErrors=false`, `EnforceCodeStyleInBuild=false`); `StyleCop.Analyzers` exists only in `Tests/Tests.csproj:20-23`; `.editorconfig` only suppresses `SA1512` (`.editorconfig:4`).
- Issue: XML-doc/StyleCop discipline is unenforced, and `GenerateDocumentationFile=true` produces CS1591 noise with no gate.
- Fix approach: Add `StyleCop.Analyzers` to the plugin project (or a `Directory.Build.props`), and enable warnings-as-errors for a curated rule set.

**Build artifacts and ignored paths:**
- Files: `.gitignore:4-8` ignores `bin/`, `obj/`, `videos/`, `release/`.
- Note: `JellyfinJav/bin/**` and `Tests/bin/**` exist locally with `net10.0` outputs, confirming a successful .NET 10 build happened outside this environment; nothing is tracked, so those artifacts are not a leak. `release/2025.05.17/meta.json` is ignored but still advertises `targetAbi: 10.10.7.0` and the old version.

## Recommended Order of Attack

1. Restore `JellyfinJav/Api/AsianscreensClient.cs` (or delete the AsianScreens providers) to make the build green.
2. Re-add the embedded `config_page.html` resource and `AssemblyVersion`/`FileVersion` to `JellyfinJav/JellyfinJav.csproj`.
3. Fix `package.py` (version source, `net10.0` path, AngleSharp version, regex) and add the 12.4 `manifest.json` entry.
4. Replace `System.Drawing.Common` cropping with a cross-platform path (or drop cropping).
5. Harden `R18Client` parsing (`Value<string>`, `TryParse`, null checks) and `Utility.ExtractCodeFromFilename`.
6. Thread `CancellationToken` through all scrapers and consolidate on one `HttpClient`/`IHttpClientFactory`.
7. Rewrite the test suite around captured fixtures; delete `progress.md` or make it accurate.
8. Update CI to .NET 10, add `global.json`, and refresh `CLAUDE.md`/`README.md`/`docker-compose.yml`.

---

*Concerns audit: 2026-11-27*
