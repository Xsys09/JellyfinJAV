---
last_mapped_commit: 127e42a7db96addaecc07ced5e91c0a2d83afe59
last_mapped_at: 2026-11-27
---
# Coding Conventions

**Analysis Date:** 2026-11-27

## Language and Compiler Settings

**Language:** C# targeting `net10.0` (`JellyfinJav/JellyfinJav.csproj`).

Compiler settings that shape all code in this repo:

- `<Nullable>enable</Nullable>` — nullable reference annotations are expected (`string?`, `Video?`, `Actress?`).
- `<ImplicitUsings>enable</ImplicitUsings>` — but explicit `using` directives are still written everywhere for clarity.
- `<GenerateDocumentationFile>true</GenerateDocumentationFile>` — XML doc comments are mandatory in practice; every public type and member has one.
- `<TreatWarningsAsErrors>false</TreatWarningsAsErrors>` and `<EnforceCodeStyleInBuild>false</EnforceCodeStyleInBuild>` — style violations do not fail the build (also set in `Directory.Packages.props` and `Tests/Tests.csproj`).
- Central package management via `Directory.Packages.props` (`ManagePackageVersionsCentrally=true`). Never put a `Version` attribute on a `PackageReference`; add the version to `Directory.Packages.props`.

## Naming Patterns

**Files:**
- One PascalCase file per primary type, matching the type name exactly: `JellyfinJav/Api/R18Client.cs`, `JellyfinJav/Providers/Utility.cs`, `JellyfinJav/Providers/R18/R18Provider.cs`.
- Exception: `JellyfinJav/PluginConfiguration.cs` holds the `ActressNameOrder` and `VideoDisplayName` enums plus `PluginConfiguration`.
- Test files use the `<TypeUnderTest>Test.cs` suffix: `Tests/R18ClientTest.cs`.

**Namespaces:**
- Block-scoped namespaces only (never file-scoped `namespace X;`).
- Root namespace `JellyfinJav`, then folder-based: `JellyfinJav.Api`, `JellyfinJav.Providers`.
- Provider namespaces add a `Provider` suffix and do **not** match the folder name:
  - `JellyfinJav/Providers/R18/*` → `JellyfinJav.Providers.R18Provider`
  - `JellyfinJav/Providers/Warashi/*` → `JellyfinJav.Providers.WarashiProvider`
  - `JellyfinJav/Providers/Asianscreens/*` → `JellyfinJav.Providers.AsianscreensProvider`
  - `JellyfinJav/Providers/Utility.cs` → `JellyfinJav.Providers`
- Tests use the flat namespace `Tests`.

**Types:**
- PascalCase: `R18Provider`, `R18ImageProvider`, `VideoResult`, `ActressNameOrder`.
- Value objects are `readonly struct` with public readonly fields: `Video` (`JellyfinJav/Api/Video.cs`), `Actress` (`JellyfinJav/Api/Actress.cs`).
- DTOs are plain `struct` with `{ get; set; }` auto-properties: `VideoResult` (`JellyfinJav/Api/VideoResult.cs`), `ActressResult` (`JellyfinJav/Api/ActressResult.cs`).
- No `record` types, no primary constructors, no interfaces defined locally (only Jellyfin interfaces are implemented).

**Members:**
- Public members PascalCase: `Name`, `Order`, `GetMetadata`, `LoadVideo`, `SearchFirst`.
- Private instance fields camelCase, no underscore prefix: `libraryManager`, `logger`.
- Private/static readonly fields PascalCase: `HttpClient`, `Context`, `CensoredWords`, `Client`.
- Local variables use `var` almost universally, even for primitives (`var subsetWidth = 379;` in `JellyfinJav/Providers/Utility.cs`).
- Method parameters camelCase (`searchCode`, `cancelToken`). Note the inconsistent spelling `cancelationToken` vs `cancelToken` across providers.

**Constants / literals:**
- Provider names are string literals repeated in several places (`"R18"`, `"Warashi"`, `"Asianscreens"`), used both as `Name` and provider-id keys.
- Log prefixes use the literal `[JellyfinJav]`.

## Code Style

**Formatting:**
- Allman braces (opening brace on its own line) at every level, including single-statement `if` bodies.
- 4-space indentation, no tabs.
- One blank line between members; no trailing blank line before a closing brace.
- `.editorconfig` is minimal (`D:\GitHub\JellyfinJAV\.editorconfig`) and only disables StyleCop `SA1512` for `*.cs`. Do not expect it to define indentation or naming rules.
- StyleCop.Analyzers is referenced **only** by `Tests/Tests.csproj`, not by `JellyfinJav/JellyfinJav.csproj` — but the source is written as if StyleCop were enforced (see docs, `this.`, using placement).

**Linting:**
- No `.eslintrc`/`biome`/Roslyn ruleset equivalent. StyleCop is the de-facto standard.
- Build does not enforce code style (`EnforceCodeStyleInBuild=false` in all three project files).
- Suppressions are inline and scoped, never global:
  - `#pragma warning disable SA1614` / `#pragma warning restore SA1614` around undocumented `<param>` elements in `JellyfinJav/Providers/R18/R18Provider.cs`.
  - `#pragma warning disable SA1600` at the top of `Tests/R18ClientTest.cs` (test methods need no XML docs).
  - `#pragma warning disable NUnit2021` / `restore` around deliberately loose assertions in `Tests/R18ClientTest.cs`.
- Do not add a bare `#pragma warning disable` without a matching `restore` in the same member/block.

## Import Organization

**Placement:**
- `using` directives go **inside** the namespace block, before any type declaration (StyleCop SA1200). Every file follows this.

**Ordering (currently inconsistent — follow this prescription):**
1. `System.*` namespaces, alphabetical.
2. Third-party namespaces (`AngleSharp.*`, `Newtonsoft.Json.*`, `Microsoft.Extensions.Logging`).
3. Jellyfin namespaces (`MediaBrowser.*`, `Jellyfin.*`, `Jellyfin.Data.*`).
4. Project namespaces (`JellyfinJav.Api`, `JellyfinJav.Providers.*`).

Examples to copy:
- `JellyfinJav/Api/WarashiClient.cs` (System first, then AngleSharp).
- `JellyfinJav/Providers/Warashi/WarashiPersonProvider.cs` (System, then JellyfinJav, then MediaBrowser, then Microsoft).

**Aliases / static usings:**
- Avoid static usings. One exists and is questionable: `using static System.Net.WebRequestMethods;` in `JellyfinJav/Providers/R18/R18ImageProvider.cs`.
- Fully qualify a type when a local field name shadows it: `Api.Video? video;` and `Api.AsianscreensClient Client` in `JellyfinJav/Providers/R18/R18Provider.cs` / `AsianscreensPersonProvider.cs`.

**No path aliases** (C# has none here). Use relative `ProjectReference` in `Tests/Tests.csproj`.

## Member Qualification

- Instance members are qualified with `this.` (`this.logger`, `this.Name`, `this.Id`). This is used consistently for fields and properties (~44 occurrences). Follow it for new instance members.
- Static members are qualified with the type name (`Plugin.Instance`, `R18Client.LoadVideo`, `Utility.CropThumb`).
- Inside `readonly struct` constructors, assign `this.Field = field;` explicitly (`JellyfinJav/Api/Video.cs`, `JellyfinJav/Api/Actress.cs`).

## XML Documentation

- Every public type, field, property, constructor, and method has a `/// <summary>` — including enum members (`JellyfinJav/PluginConfiguration.cs`).
- Interface implementations use `/// <inheritdoc />` instead of repeating the summary (`R18Provider`, `R18ImageProvider`, `WarashiPersonProvider`).
- Constructors document each parameter with `<param name="x">...</param>`; methods returning values document `<returns>`.
- Public struct fields document the field, not a property (`/// <summary>The jav code. Ex: ABP-001.</summary>`).
- Single-line summaries are the norm; multi-line summaries are used when explaining a workaround (e.g. `Utility.GetVideoOriginalTitle`).
- `/// <see cref="X" />` is used for cross-references (`JellyfinJav/Providers/Utility.cs`, `JellyfinJav/Extensions.cs`).

## Async Conventions

- `async Task<T>` for I/O; `Task` only for side-effect methods (`Utility.CropThumb`).
- No `Async` suffix — method names mirror the operation: `Search`, `LoadVideo`, `GetMetadata`, `GetImages`, `GetImageResponse`. Keep this pattern even though it violates common .NET guidance.
- In library code (`JellyfinJav/`), always append `.ConfigureAwait(false)` to awaited calls (12 occurrences). Follow this for every new await in the plugin.
- Tests are the exception: `Tests/R18ClientTest.cs` mixes `.ConfigureAwait(true)` and `.ConfigureAwait(false)`, and sometimes omits it. Prefer `.ConfigureAwait(false)` in new tests for consistency with the library.
- Nullable return convention for "not found": `Task<Video?>`, `Task<Actress?>`, `Task<string?>`. Callers check `HasValue` on structs and `is null` / `string.IsNullOrEmpty` on references.

## Error Handling

**Strategy:** Return sentinel values (`null`, empty collections) instead of throwing for expected failures. Do not introduce exception types.

Patterns observed:
- Failed HTTP request → `return null;` (`R18Client.LoadVideo`, `WarashiClient.LoadActress`) or an empty list (`R18Client.Search` returns the empty `videos` list with the comment `// Return empty list if request fails`).
- Missing provider id → `return Array.Empty<RemoteImageInfo>();` (`JellyfinJav/Providers/R18/R18ImageProvider.cs`, `WarashiPersonImageProvider.cs`).
- Missing metadata → `return new MetadataResult<Movie>();` (empty result, `HasMetadata` left false) in `JellyfinJav/Providers/R18/R18Provider.cs`.
- Parse failure → guard and bail: `if (id is null || name is null) { return null; }` (`JellyfinJav/Api/WarashiClient.cs`).
- Best-effort probing loops swallow expected exceptions and rethrow cancellation:
  ```csharp
  catch (HttpRequestException) { /* try next */ }
  catch (OperationCanceledException) { throw; }
  catch (Exception) { /* try next */ }
  ```
  See `R18ImageProvider.GetValidImageUrl` (`JellyfinJav/Providers/R18/R18ImageProvider.cs`).
- Only one `throw` in production code: `throw new System.Exception("Impossible to reach.")` in the default arm of the `VideoDisplayName` switch in `JellyfinJav/Providers/Utility.cs`. Prefer `InvalidOperationException` if adding new unreachable branches.
- Never swallow `OperationCanceledException` — always rethrow it, as `GetValidImageUrl` does.
- Do not use `catch (Exception)` silently in new code; if you must, add a comment explaining the fallback (as the existing code does).

## Logging

**Framework:** `Microsoft.Extensions.Logging.ILogger<T>`, injected via constructor into providers.

**Pattern:**
```csharp
this.logger.LogInformation("[JellyfinJav] R18 - originalTitle: " + originalTitle);
```
- Prefix every message with `[JellyfinJav] <ProviderName> - `.
- Use `LogInformation` for scan/trace messages; no `LogWarning`/`LogError` currently exist.
- Messages are built with string concatenation, **not** structured templates. Keep the concatenation style for consistency (e.g. `"[JellyfinJav] Warashi - Scanning: " + info.Name`).
- Client classes (`R18Client`, `WarashiClient`) take no logger — logging lives in providers.

## Comments

- Inline comments explain *why* or flag workarounds, not *what*:
  - `// Jellyfin will always refresh metadata unless Overview exists.` / `// So giving Overview a zero width character to prevent that.` (`WarashiPersonProvider.cs`, `AsianscreensPersonProvider.cs`).
  - `// Changing the actress name but still keeping them associated with their videos will be a challenge.`
- Short trailing comments mark fallbacks: `// Return an empty collection, not null`, `// Convert to a List to avoid potential issues`.
- Casing is inconsistent (`// create a new bitmap with the desired dimensions` lowercase vs `// First try asian-female-pornstar`). Prefer sentence case for new comments.
- No TODO/FIXME/HACK markers exist; do not add them — open an issue instead.

## Data and API Patterns

**HTTP:**
- Each provider/client declares its own `private static readonly HttpClient HttpClient = new HttpClient();` (e.g. `WarashiClient`, `R18ImageProvider`, `WarashiPersonProvider`).
- `R18Client` additionally creates a fresh `HttpClient` inside `Search` and `LoadVideo` and sets headers on it. When touching `R18Client`, prefer the static-field pattern used by the other clients and set headers once.
- Always pass `CancellationToken` to `GetAsync`/`PostAsync` in provider code: `HttpClient.GetAsync(url, cancelToken)`.
- Browser-like headers (Host, Accept, AcceptEncoding, AcceptLanguage, UserAgent) are set inline on the client; the UA string is a hard-coded Firefox string (`JellyfinJav/Api/R18Client.cs`).

**HTML scraping:**
- AngleSharp `IBrowsingContext` is a `private static readonly` field; documents are opened with `await Context.OpenAsync(req => req.Content(html)).ConfigureAwait(false)`.
- Selectors use CSS query syntax via `doc.QuerySelector(...)` / `doc.QuerySelectorAll(...)` with null-conditional chaining (`?.TextContent`, `?.GetAttribute("href")`).
- Extracted values are normalized by small `private static` helpers named `Extract*` / `Normalize*` (`ExtractId`, `ExtractBirthdate`, `ExtractCover`, `NormalizeName`, `NormalizeTitle`, `NormalizeActress`).

**JSON:**
- `Newtonsoft.Json.Linq.JObject` is used for R18 payloads (`JObject.Parse`, `json["field"]?.ToString()`), even though `System.Text.Json` is also imported in `JellyfinJav/Api/R18Client.cs`. Use `JObject` when editing that client; don't mix in `System.Text.Json` deserialization.
- `System.Text.Json.Serialization` is only referenced by `VideoResult`/`ActressResult` imports, not actually used.

**Regex:**
- Construct `new Regex(pattern)` locally in methods; add `RegexOptions.Compiled` only in hot/repeated paths (`Utility.ExtractCodeFromFilename`).
- Prefer `Regex.Match(input, pattern)` static form for single one-shot matches (`WarashiClient.ExtractId`).

**Configuration:**
- Access plugin settings through the singleton: `Plugin.Instance?.Configuration.ActressNameOrder` (`JellyfinJav/Providers/R18/R18Provider.cs`), `Plugin.Instance?.Configuration.VideoDisplayName` (`JellyfinJav/Providers/Utility.cs`).
- New settings are added as auto-properties on `PluginConfiguration` (`JellyfinJav/PluginConfiguration.cs`) with a sensible default and XML doc, plus a `<select>` option in `JellyfinJav/config_page.html`.

**Collections:**
- Return the most general type: `IEnumerable<T>` for search results (`IEnumerable<VideoResult>`, `IEnumerable<ActressResult>`, `IEnumerable<RemoteImageInfo>`).
- Use `Array.Empty<T>()` for empty fixed-size returns; use `new List<T>()` for built-up collections.
- LINQ query syntax (`from x in await ... select new ...`) is used in person providers; method syntax (`.Select(...).ToList()`) in `R18Provider.GetSearchResults`. Match the surrounding file.

## Equality and Value Types

- `readonly struct` value objects implement `==`, `!=`, `Equals(object?)`, `GetHashCode()`, and `ToString()` (`JellyfinJav/Api/Video.cs`, `JellyfinJav/Api/Actress.cs`).
- Collection fields are compared with `SequenceEqual` inside `==`.
- `Equals` uses the pattern `return obj is Video o && this == o;`.
- `ToString()` prints every field, one per line, for debugging and test assertions.
- Follow this full set when adding a new value object; do not rely on the compiler-generated record equality (records are not used).

## Function Design

- Small, single-purpose methods. Provider methods are typically 20–40 lines; the longest is `R18Client.LoadVideo` (~50 lines).
- Multi-parameter constructors are called with **named arguments** everywhere: `new Video(id: ..., code: ..., title: ...)` in `JellyfinJav/Api/R18Client.cs` and `Tests/R18ClientTest.cs`. Follow this for any constructor with more than 2 parameters.
- Expression-bodied members only for one-liners: `public string Name => "R18";`, `public bool Supports(BaseItem item) => item is Movie;`.
- Helper methods that do not touch instance state are `private static` (`NormalizeActressName`, `AddActressesToPeople` is instance because it logs).

## Module Design

- `public static class` for stateless clients and helpers: `R18Client`, `WarashiClient`, `Utility`, `Extensions`.
- Providers are `public class` implementing Jellyfin interfaces, with constructor injection of `ILogger<T>` and (where needed) `ILibraryManager`.
- No barrel/index files; consumers import the concrete namespace.
- Interfaces come from Jellyfin (`IRemoteMetadataProvider<,>`, `IRemoteImageProvider`, `IExternalId`, `IHasOrder`), never defined locally.
- Provider classes are registered by Jellyfin via assembly scanning — no DI registration file to update. Adding a new provider means adding the class in `JellyfinJav/Providers/<Name>/`.

---

*Convention analysis: 2026-11-27*
