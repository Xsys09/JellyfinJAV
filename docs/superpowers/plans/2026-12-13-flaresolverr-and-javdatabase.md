# FlareSolverr-backed R18 + Javdatabase Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Restore R18 metadata by routing r18.dev through an optional FlareSolverr instance, and add a Cloudflare-free Javdatabase movie provider.

**Architecture:** `FlareSolverrClient` is a tiny POST `/v1` wrapper; `R18Client` uses it when `PluginConfiguration.FlareSolverrUrl` is set and otherwise keeps direct requests with explicit Cloudflare logging. `JavdatabaseClient` scrapes the javdatabase.com detail page with AngleSharp, and `JavdatabaseProvider` / `JavdatabaseExternalId` / `JavdatabaseImageProvider` plug it into Jellyfin's provider discovery like the existing R18 classes.

**Tech Stack:** C# / .NET 10, Jellyfin 12.4 provider interfaces, AngleSharp 1.1.2, Newtonsoft.Json, System.Text.Json, NUnit 4.

**Spec:** `docs/superpowers/specs/2026-12-13-flaresolverr-and-javdatabase-design.md`

## Global Constraints

- Target framework is `net10.0`; do not add packages or target older frameworks.
- Do not add new runtime DLLs to the plugin package. AngleSharp is the only shipped dependency; FlareSolverrSharp stays an unused compile-time reference.
- FlareSolverr is optional: an empty/whitespace `FlareSolverrUrl` means direct HTTP requests.
- The stored `Javdatabase` provider id is the DVD id (`NKKD-119`), not the content id.
- Deterministic tests must not hit the network; live checks are `[Explicit]`.
- Public members need XML doc comments (StyleCop runs in the plugin project), matching the surrounding code.
- Provider discovery is automatic; do not add a service registrator.
- The in-plugin provider enable/order list stays informational; do not wire gating.

## Review Focus

- **Code without a hyphen or with an extension** (`abp200.mkv`, `ssis064`): `Utility.ExtractCodeFromFilename` returns the filename unchanged, so `JavdatabaseClient.NormalizeCode` must recover `ABP-200`; a wrong guess produces a 404 and an empty search.
- **javdatabase page missing a field** (no actresses, no cover, no date): parsing must yield a partial `Video`, never throw a null-reference.
- **r18.dev returns a Cloudflare challenge**: `R18Client` must return empty/null and log the block, not throw on HTML parsed as JSON.
- **FlareSolverr down or slow**: a configured-but-failing FlareSolverr must fail fast with a log line, not hang or throw.
- **Old config without the new field**: `FlareSolverrUrl` may deserialize as null; treat it as empty everywhere.

---

### Task 1: FlareSolverr client + configuration

**Files:**
- Create: `JellyfinJav/Api/FlareSolverrClient.cs`
- Modify: `JellyfinJav/PluginConfiguration.cs` (add property after `EnableActresses`)
- Modify: `JellyfinJav/config_page.html` (field, load, save)
- Test: `Tests/FlareSolverrClientTest.cs`

**Interfaces:**
- Consumes: `Plugin.Instance?.Configuration.FlareSolverrUrl`
- Produces:
  - `FlareSolverrClient.BuildRequestJson(string url) -> string`
  - `FlareSolverrClient.ParseResponse(string json) -> string?`
  - `FlareSolverrClient.GetAsync(string url, ILogger? logger, CancellationToken token) -> Task<string?>`
  - `FlareSolverrClient.GetAsync(string url, ILogger? logger, CancellationToken token, string? baseUrl, HttpClient httpClient) -> Task<string?>`

- [ ] **Step 1: Write the failing tests**

Create `Tests/FlareSolverrClientTest.cs`:

```csharp
#pragma warning disable SA1600

namespace Tests
{
    using System;
    using System.Net;
    using System.Net.Http;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using JellyfinJav.Api;
    using NUnit.Framework;

    public class FlareSolverrClientTest
    {
        private sealed class StubHandler : HttpMessageHandler
        {
            private readonly Func<HttpRequestMessage, HttpResponseMessage> respond;

            public StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) => this.respond = respond;

            public Uri? LastRequestUri { get; private set; }

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                this.LastRequestUri = request.RequestUri;
                return Task.FromResult(this.respond(request));
            }
        }

        [Test]
        public void BuildRequestJson_UsesRequestGetAndEscapesUrl()
        {
            const string url = "https://r18.dev/videos/vod/movies/detail/-/dvd_id=NKKD-119/json?a=1&b=\"x\"";

            var json = FlareSolverrClient.BuildRequestJson(url);

            using var doc = JsonDocument.Parse(json);
            Assert.Multiple(() =>
            {
                Assert.That(doc.RootElement.GetProperty("cmd").GetString(), Is.EqualTo("request.get"));
                Assert.That(doc.RootElement.GetProperty("url").GetString(), Is.EqualTo(url));
                Assert.That(doc.RootElement.GetProperty("maxTimeout").GetInt32(), Is.EqualTo(60000));
            });
        }

        [Test]
        public void ParseResponse_ReturnsSolutionResponse()
        {
            const string json = "{\"status\":\"ok\",\"solution\":{\"response\":\"{\\\"content_id\\\":\\\"nkkd00119\\\"}\"}}";

            Assert.That(FlareSolverrClient.ParseResponse(json), Is.EqualTo("{\"content_id\":\"nkkd00119\"}"));
        }

        [Test]
        public void ParseResponse_ReturnsNullOnErrorStatus()
        {
            const string json = "{\"status\":\"error\",\"message\":\"Challenge not solved\"}";

            Assert.That(FlareSolverrClient.ParseResponse(json), Is.Null);
        }

        [Test]
        public void ParseResponse_ReturnsNullOnMalformedJson()
        {
            Assert.That(FlareSolverrClient.ParseResponse("<html>Just a moment...</html>"), Is.Null);
        }

        [Test]
        public async Task GetAsync_PostsToV1AndReturnsBody()
        {
            var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{\"status\":\"ok\",\"solution\":{\"response\":\"body\"}}"),
            });
            using var client = new HttpClient(handler);

            var result = await FlareSolverrClient.GetAsync("https://r18.dev/x", null, CancellationToken.None, "http://flare.test:8191/", client);

            Assert.Multiple(() =>
            {
                Assert.That(result, Is.EqualTo("body"));
                Assert.That(handler.LastRequestUri, Is.EqualTo(new Uri("http://flare.test:8191/v1")));
            });
        }

        [Test]
        public async Task GetAsync_NotConfigured_ReturnsNull()
        {
            using var client = new HttpClient(new StubHandler(_ => throw new AssertionException("must not send")));

            var result = await FlareSolverrClient.GetAsync("https://r18.dev/x", null, CancellationToken.None, null, client);

            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task GetAsync_FlareSolverrUnavailable_ReturnsNullWithoutThrowing()
        {
            using var client = new HttpClient(new StubHandler(_ => throw new HttpRequestException("connection refused")));

            var result = await FlareSolverrClient.GetAsync("https://r18.dev/x", null, CancellationToken.None, "http://flare.test:8191", client);

            Assert.That(result, Is.Null);
        }
    }
}
```

- [ ] **Step 2: Run the tests to verify they fail**

Run: `dotnet test Tests/Tests.csproj --filter "FullyQualifiedName~FlareSolverrClientTest"`
Expected: build FAILS with `The name 'FlareSolverrClient' does not exist`.

- [ ] **Step 3: Implement `FlareSolverrClient`**

Create `JellyfinJav/Api/FlareSolverrClient.cs`:

```csharp
namespace JellyfinJav.Api
{
    using System;
    using System.Net.Http;
    using System.Text;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Microsoft.Extensions.Logging;

    /// <summary>Minimal client for a FlareSolverr instance.</summary>
    public static class FlareSolverrClient
    {
        private static readonly HttpClient HttpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(90) };

        /// <summary>Builds the FlareSolverr request body.</summary>
        /// <param name="url">The URL to fetch through FlareSolverr.</param>
        /// <returns>The JSON request body.</returns>
        public static string BuildRequestJson(string url)
        {
            return JsonSerializer.Serialize(new
            {
                cmd = "request.get",
                url,
                maxTimeout = 60000,
            });
        }

        /// <summary>Extracts the solved page body from a FlareSolverr response.</summary>
        /// <param name="json">The raw FlareSolverr response JSON.</param>
        /// <returns>The solved response body, or null when the solve failed.</returns>
        public static string? ParseResponse(string json)
        {
            try
            {
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;
                if (!root.TryGetProperty("status", out var status) || status.GetString() != "ok")
                {
                    return null;
                }

                if (!root.TryGetProperty("solution", out var solution) ||
                    !solution.TryGetProperty("response", out var response))
                {
                    return null;
                }

                var text = response.GetString();
                return string.IsNullOrWhiteSpace(text) ? null : text;
            }
            catch (JsonException)
            {
                return null;
            }
        }

        /// <summary>Fetches a URL through FlareSolverr when it is configured.</summary>
        /// <param name="url">The URL to fetch.</param>
        /// <param name="logger">Optional logger.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page body, or null when FlareSolverr is not configured or failed.</returns>
        public static Task<string?> GetAsync(string url, ILogger? logger, CancellationToken token)
        {
            return GetAsync(url, logger, token, Plugin.Instance?.Configuration.FlareSolverrUrl, HttpClient);
        }

        /// <summary>Fetches a URL through FlareSolverr using an explicit base URL and HTTP client.</summary>
        /// <param name="url">The URL to fetch.</param>
        /// <param name="logger">Optional logger.</param>
        /// <param name="token">Cancellation token.</param>
        /// <param name="baseUrl">The FlareSolverr base URL, or null to disable.</param>
        /// <param name="httpClient">The HTTP client to use.</param>
        /// <returns>The page body, or null when FlareSolverr is not configured or failed.</returns>
        public static async Task<string?> GetAsync(string url, ILogger? logger, CancellationToken token, string? baseUrl, HttpClient httpClient)
        {
            if (string.IsNullOrWhiteSpace(baseUrl))
            {
                return null;
            }

            try
            {
                using var content = new StringContent(BuildRequestJson(url), Encoding.UTF8, "application/json");
                using var response = await httpClient.PostAsync(baseUrl.TrimEnd('/') + "/v1", content, token).ConfigureAwait(false);
                var body = await response.Content.ReadAsStringAsync(token).ConfigureAwait(false);
                if (!response.IsSuccessStatusCode)
                {
                    logger?.LogWarning("[JellyfinJav] FlareSolverr - HTTP {Status} from {Url}", (int)response.StatusCode, baseUrl);
                    return null;
                }

                var solved = ParseResponse(body);
                if (solved is null)
                {
                    logger?.LogWarning("[JellyfinJav] FlareSolverr - did not solve the challenge for {Url}", url);
                }

                return solved;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                logger?.LogWarning(ex, "[JellyfinJav] FlareSolverr - request failed for {Url}", url);
                return null;
            }
        }
    }
}
```

- [ ] **Step 4: Add the configuration property**

In `JellyfinJav/PluginConfiguration.cs`, after `EnableActresses`:

```csharp
        /// <summary>Gets or sets the FlareSolverr base URL. Empty disables FlareSolverr.</summary>
        public string FlareSolverrUrl { get; set; } = string.Empty;
```

- [ ] **Step 5: Add the config-page field**

In `JellyfinJav/config_page.html`, after the Video Display Name `selectContainer` and before the first `<hr class="metadata-divider">`:

```html
                    <div class="inputContainer">
                        <label class="inputLabel" for="flareSolverrUrl">FlareSolverr URL</label>
                        <input is="emby-input" type="text" id="flareSolverrUrl" placeholder="http://localhost:8191" />
                        <div class="fieldDescription">Optional. Used to get past r18.dev's Cloudflare challenge. Leave empty to disable.</div>
                    </div>
```

In the `pageshow` handler after the video display name lines:

```javascript
                    document.getElementById('flareSolverrUrl').value = config.FlareSolverrUrl || '';
```

In the submit handler's `config` object, after `VideoDisplayName`:

```javascript
                    FlareSolverrUrl: document.getElementById('flareSolverrUrl').value,
```

- [ ] **Step 6: Run the tests to verify they pass**

Run: `dotnet test Tests/Tests.csproj --filter "FullyQualifiedName~FlareSolverrClientTest"`
Expected: 7 passed.

- [ ] **Step 7: Commit**

```bash
git add JellyfinJav/Api/FlareSolverrClient.cs JellyfinJav/PluginConfiguration.cs JellyfinJav/config_page.html Tests/FlareSolverrClientTest.cs
git commit -m "feat: add optional FlareSolverr client and configuration"
```

---

### Task 2: R18 client uses FlareSolverr and survives Cloudflare

**Files:**
- Modify: `JellyfinJav/Api/R18Client.cs`
- Modify: `JellyfinJav/Providers/R18/R18Provider.cs`
- Modify: `JellyfinJAV/JellyfinJav/JellyfinJav.csproj` (InternalsVisibleTo)
- Test: `Tests/R18ClientFetchTest.cs`

**Interfaces:**
- Consumes: `FlareSolverrClient.GetAsync` from Task 1.
- Produces:
  - `internal static Task<string?> R18Client.GetStringAsync(string url, HttpClient directClient, ILogger? logger, CancellationToken token)`
  - `public static Task<IEnumerable<VideoResult>> R18Client.Search(string searchCode, ILogger? logger = null)`
  - `public static Task<Video?> R18Client.SearchFirst(string searchCode, ILogger? logger = null)`
  - `public static Task<Video?> R18Client.LoadVideo(string id, ILogger? logger = null)`

- [ ] **Step 1: Expose internals to the test project**

In `JellyfinJav/JellyfinJav.csproj`, add:

```xml
  <ItemGroup>
    <InternalsVisibleTo Include="Tests" />
  </ItemGroup>
```

- [ ] **Step 2: Write the failing tests**

Create `Tests/R18ClientFetchTest.cs`:

```csharp
#pragma warning disable SA1600

namespace Tests
{
    using System;
    using System.Net;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using JellyfinJav.Api;
    using NUnit.Framework;

    public class R18ClientFetchTest
    {
        private sealed class StubHandler : HttpMessageHandler
        {
            private readonly Func<HttpRequestMessage, HttpResponseMessage> respond;

            public StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) => this.respond = respond;

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
                => Task.FromResult(this.respond(request));
        }

        [Test]
        public async Task GetStringAsync_CloudflareChallenge_ReturnsNull()
        {
            using var client = new HttpClient(new StubHandler(_ =>
            {
                var response = new HttpResponseMessage(HttpStatusCode.Forbidden)
                {
                    Content = new StringContent("<html>Just a moment...</html>"),
                };
                response.Headers.Add("CF-Mitigated", "challenge");
                return response;
            }));

            var result = await R18Client.GetStringAsync("https://r18.dev/x/json", client, null, CancellationToken.None);

            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task GetStringAsync_Success_ReturnsBody()
        {
            using var client = new HttpClient(new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{\"content_id\":\"x\"}"),
            }));

            var result = await R18Client.GetStringAsync("https://r18.dev/x/json", client, null, CancellationToken.None);

            Assert.That(result, Is.EqualTo("{\"content_id\":\"x\"}"));
        }
    }
}
```

- [ ] **Step 3: Run the tests to verify they fail**

Run: `dotnet test Tests/Tests.csproj --filter "FullyQualifiedName~R18ClientFetchTest"`
Expected: build FAILS with `'R18Client' does not contain a definition for 'GetStringAsync'`.

- [ ] **Step 4: Implement the fetch helper and wire it into `R18Client`**

In `JellyfinJav/Api/R18Client.cs`:

Add `using Microsoft.Extensions.Logging;` and `using System.Net;` (keep existing usings).

Add a shared header helper:

```csharp
        private static HttpClient CreateDirectClient()
        {
            var client = new HttpClient();
            client.DefaultRequestHeaders.Host = "r18.dev";
            client.DefaultRequestHeaders.Accept.Add(new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue("application/xhtml+xml"));
            client.DefaultRequestHeaders.AcceptEncoding.Add(new System.Net.Http.Headers.StringWithQualityHeaderValue("deflate"));
            client.DefaultRequestHeaders.AcceptLanguage.Add(new System.Net.Http.Headers.StringWithQualityHeaderValue("en-US"));
            client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36");
            return client;
        }

        internal static async Task<string?> GetStringAsync(string url, HttpClient directClient, ILogger? logger, CancellationToken token)
        {
            var flareSolverrUrl = Plugin.Instance?.Configuration.FlareSolverrUrl;
            if (!string.IsNullOrWhiteSpace(flareSolverrUrl))
            {
                return await FlareSolverrClient.GetAsync(url, logger, token).ConfigureAwait(false);
            }

            using var response = await directClient.GetAsync(url, token).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                if (response.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.ServiceUnavailable)
                {
                    logger?.LogWarning(
                        "[JellyfinJav] R18 - r18.dev blocked the request (HTTP {Status}, Cloudflare challenge). Configure the FlareSolverr URL in the plugin settings.",
                        (int)response.StatusCode);
                }
                else
                {
                    logger?.LogWarning("[JellyfinJav] R18 - r18.dev returned HTTP {Status} for {Url}", (int)response.StatusCode, url);
                }

                return null;
            }

            return await response.Content.ReadAsStringAsync(token).ConfigureAwait(false);
        }
```

Rewrite `Search`:

```csharp
        public static async Task<IEnumerable<VideoResult>> Search(string searchCode, ILogger? logger = null)
        {
            var videos = new List<VideoResult>();
            using var client = CreateDirectClient();
            var jsonContent = await GetStringAsync($"https://r18.dev/videos/vod/movies/detail/-/dvd_id={searchCode}/json", client, logger, CancellationToken.None).ConfigureAwait(false);

            if (string.IsNullOrEmpty(jsonContent))
            {
                return videos;
            }

            try
            {
                var jsonObject = JObject.Parse(jsonContent);
                var contentId = jsonObject["content_id"]?.ToString();
                var large2Url = jsonObject["images"]?["jacket_image"]?["large2"]?.ToString();
                if (string.IsNullOrEmpty(contentId) || !Uri.TryCreate(large2Url, UriKind.Absolute, out var cover))
                {
                    logger?.LogWarning("[JellyfinJav] R18 - Unexpected search response for {Code}", searchCode);
                    return videos;
                }

                videos.Add(new VideoResult
                {
                    Code = searchCode.ToUpperInvariant(),
                    Id = contentId,
                    Cover = cover,
                });
            }
            catch (JsonException ex)
            {
                logger?.LogWarning(ex, "[JellyfinJav] R18 - Could not parse search response for {Code}", searchCode);
            }

            return videos;
        }
```

Rewrite `SearchFirst`:

```csharp
        public static async Task<Video?> SearchFirst(string searchCode, ILogger? logger = null)
        {
            var results = await Search(searchCode, logger).ConfigureAwait(false);

            if (results.Any())
            {
                return await LoadVideo(results.First().Id, logger).ConfigureAwait(false);
            }

            return null;
        }
```

Rewrite `LoadVideo` parsing with the same `GetStringAsync`:

```csharp
        public static async Task<Video?> LoadVideo(string id, ILogger? logger = null)
        {
            using var client = CreateDirectClient();
            var jsonContent = await GetStringAsync($"https://r18.dev/videos/vod/movies/detail/-/combined={id}/json", client, logger, CancellationToken.None).ConfigureAwait(false);
            if (string.IsNullOrEmpty(jsonContent))
            {
                return null;
            }

            try
            {
                var json = JObject.Parse(jsonContent);
                string code = json["dvd_id"]?.ToString() ?? "N/A";
                string title = json["title_en"]?.ToString() ?? "N/A";
                var actresses = json["actresses"]?.Select(c => c["name_romaji"]?.ToString()).Where(n => !string.IsNullOrEmpty(n)).Select(n => n!) ?? Enumerable.Empty<string>();
                var genres = json["categories"]?.Select(c => c["name_en"]?.ToString()).Where(n => !string.IsNullOrEmpty(n)).Select(n => n!) ?? Enumerable.Empty<string>();
                string? studio = json["label_name_en"]?.ToString();
                string? cover = json["jacket_full_url"]?.ToString();
                string? boxArt = cover?.Replace("pl.jpg", "ps.jpg");
                DateTime? releaseDate = DateTime.TryParseExact(json["release_date"]?.ToString(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDate)
                    ? parsedDate
                    : null;

                if (title is null || code is null)
                {
                    return null;
                }

                title = NormalizeTitle(title, actresses);

                return new Video(
                    id: id,
                    code: code,
                    title: title,
                    actresses: actresses,
                    genres: genres,
                    studio: studio,
                    boxArt: boxArt,
                    cover: cover,
                    releaseDate: releaseDate);
            }
            catch (JsonException ex)
            {
                logger?.LogWarning(ex, "[JellyfinJav] R18 - Could not parse video response for {Id}", id);
                return null;
            }
        }
```

- [ ] **Step 5: Pass the logger from the provider**

In `JellyfinJav/Providers/R18/R18Provider.cs`, change the three calls:

```csharp
video = await R18Client.LoadVideo(info.ProviderIds["R18"], this.logger).ConfigureAwait(false);
...
video = await R18Client.SearchFirst(code, this.logger).ConfigureAwait(false);
...
var searchResults = await R18Client.Search(javCode, this.logger).ConfigureAwait(false);
```

- [ ] **Step 6: Run the tests to verify they pass**

Run: `dotnet test Tests/Tests.csproj --filter "FullyQualifiedName~R18ClientFetchTest"`
Expected: 2 passed.

- [ ] **Step 7: Commit**

```bash
git add JellyfinJav/Api/R18Client.cs JellyfinJav/Providers/R18/R18Provider.cs JellyfinJav/JellyfinJav.csproj Tests/R18ClientFetchTest.cs
git commit -m "fix: route r18.dev through FlareSolverr when configured and log Cloudflare blocks"
```

---

### Task 3: Javdatabase client

**Files:**
- Create: `JellyfinJav/Api/JavdatabaseClient.cs`
- Test: `Tests/JavdatabaseClientTest.cs`

**Interfaces:**
- Consumes: `Video` struct.
- Produces:
  - `JavdatabaseClient.NormalizeCode(string input) -> string`
  - `JavdatabaseClient.ParseDetail(string html, string code) -> Video?`
  - `JavdatabaseClient.LoadVideo(string code, CancellationToken token) -> Task<Video?>`

- [ ] **Step 1: Write the failing tests**

Create `Tests/JavdatabaseClientTest.cs`:

```csharp
#pragma warning disable SA1600

namespace Tests
{
    using System;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using JellyfinJav.Api;
    using NUnit.Framework;

    public class JavdatabaseClientTest
    {
        private const string MovieHtml = """
            <html>
            <head><meta property="og:image" content="https://example.test/fallback.jpg" /></head>
            <body>
            <div id="poster-container"><img src="https://example.test/cover.jpg" /></div>
            <p class="mb-1"><b>Title: </b>Dash Cam Cheating 6</p>
            <p class="mb-1"><b>DVD ID: </b>NKKD-119</p>
            <p class="mb-1"><b>Release Date: </b>2019-03-06</p>
            <p class="mb-1"><b>Studio: </b><span><a href="/studios/jet-eizo/" rel="tag">JET Eizo</a></span></p>
            <p class="mb-1"><b>Genre(s): </b><span><a href="/genres/big-asses/" rel="tag">Big Asses</a></span> <span><a href="/genres/cheating-wife/" rel="tag">Cheating Wife</a></span></p>
            <p class="mb-1"><b>Idol(s)/Actress(es): </b><span><a href="/idols/aika-yumeno/">Aika Yumeno</a></span></p>
            </body>
            </html>
            """;

        [TestCase("NKKD-119", "NKKD-119")]
        [TestCase("nkkd119", "NKKD-119")]
        [TestCase("abp200.mkv", "ABP-200")]
        [TestCase("some text SSIS-064 more text", "SSIS-064")]
        public void NormalizeCode_ExtractsCode(string input, string expected)
        {
            Assert.That(JavdatabaseClient.NormalizeCode(input), Is.EqualTo(expected));
        }

        [Test]
        public void ParseDetail_ReadsEveryField()
        {
            var video = JavdatabaseClient.ParseDetail(MovieHtml, "NKKD-119");

            Assert.That(video, Is.Not.Null);
            var value = video!.Value;
            Assert.Multiple(() =>
            {
                Assert.That(value.Id, Is.EqualTo("NKKD-119"));
                Assert.That(value.Code, Is.EqualTo("NKKD-119"));
                Assert.That(value.Title, Is.EqualTo("Dash Cam Cheating 6"));
                Assert.That(value.Studio, Is.EqualTo("JET Eizo"));
                Assert.That(value.Genres, Is.EqualTo(new[] { "Big Asses", "Cheating Wife" }));
                Assert.That(value.Actresses, Is.EqualTo(new[] { "Aika Yumeno" }));
                Assert.That(value.Cover, Is.EqualTo("https://example.test/cover.jpg"));
                Assert.That(value.ReleaseDate, Is.EqualTo(new DateTime(2019, 3, 6)));
            });
        }

        [Test]
        public void ParseDetail_MissingOptionalFields_ReturnsPartialVideo()
        {
            const string html = "<html><body><p class=\"mb-1\"><b>Title: </b>Only A Title</p></body></html>";

            var video = JavdatabaseClient.ParseDetail(html, "ZZZZ-999");

            Assert.That(video, Is.Not.Null);
            Assert.Multiple(() =>
            {
                Assert.That(video!.Value.Title, Is.EqualTo("Only A Title"));
                Assert.That(video.Value.Code, Is.EqualTo("ZZZZ-999"));
                Assert.That(video.Value.Studio, Is.Null);
                Assert.That(video.Value.Actresses, Is.Empty);
                Assert.That(video.Value.ReleaseDate, Is.Null);
            });
        }

        [Test]
        public void ParseDetail_NoTitle_ReturnsNull()
        {
            Assert.That(JavdatabaseClient.ParseDetail("<html><body>Not found</body></html>", "ZZZZ-999"), Is.Null);
        }

        [Test]
        [Explicit("Hits javdatabase.com")]
        public async Task LoadVideo_Live()
        {
            var video = await JavdatabaseClient.LoadVideo("NKKD-119", CancellationToken.None);

            Assert.That(video, Is.Not.Null);
            Assert.That(video!.Value.Code, Is.EqualTo("NKKD-119"));
        }
    }
}
```

- [ ] **Step 2: Run the tests to verify they fail**

Run: `dotnet test Tests/Tests.csproj --filter "FullyQualifiedName~JavdatabaseClientTest"`
Expected: build FAILS with `The name 'JavdatabaseClient' does not exist`.

- [ ] **Step 3: Implement `JavdatabaseClient`**

Create `JellyfinJav/Api/JavdatabaseClient.cs`:

```csharp
namespace JellyfinJav.Api
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Net.Http;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using AngleSharp.Dom;
    using AngleSharp.Html.Parser;

    /// <summary>A web scraping client for javdatabase.com.</summary>
    public static class JavdatabaseClient
    {
        private static readonly HttpClient HttpClient = new HttpClient();
        private static readonly Regex CodePattern = new Regex(@"([A-Za-z]+)-?(\d+)", RegexOptions.Compiled);

        /// <summary>Normalizes a filename or code into a JAV code such as <c>ABP-200</c>.</summary>
        /// <param name="input">A filename, title, or code.</param>
        /// <returns>The normalized code, or the trimmed input when no code is found.</returns>
        public static string NormalizeCode(string input)
        {
            var match = CodePattern.Match(input ?? string.Empty);
            if (!match.Success)
            {
                return input?.Trim() ?? string.Empty;
            }

            return $"{match.Groups[1].Value.ToUpperInvariant()}-{match.Groups[2].Value}";
        }

        /// <summary>Parses a javdatabase.com movie detail page.</summary>
        /// <param name="html">The page HTML.</param>
        /// <param name="code">The code used as a fallback identifier.</param>
        /// <returns>The parsed video, or null when the page has no movie title.</returns>
        public static Video? ParseDetail(string html, string code)
        {
            var document = new HtmlParser().ParseDocument(html);

            var title = FieldText(document, "Title");
            if (string.IsNullOrWhiteSpace(title))
            {
                return null;
            }

            var dvdId = FieldText(document, "DVD ID") ?? NormalizeCode(code);
            var cover = document.QuerySelector("#poster-container img")?.GetAttribute("src")
                ?? document.QuerySelector("meta[property='og:image']")?.GetAttribute("content");
            DateTime? releaseDate = DateTime.TryParseExact(
                FieldText(document, "Release Date"),
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var parsedDate)
                ? parsedDate
                : null;

            return new Video(
                id: dvdId,
                code: dvdId,
                title: title,
                actresses: FieldLinks(document, "Idol(s)/Actress(es)"),
                genres: FieldLinks(document, "Genre(s)"),
                studio: FieldLinks(document, "Studio").FirstOrDefault(),
                boxArt: null,
                cover: cover,
                releaseDate: releaseDate);
        }

        /// <summary>Fetches and parses a movie by code.</summary>
        /// <param name="code">The JAV code.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The parsed video, or null when the page does not exist.</returns>
        public static async Task<Video?> LoadVideo(string code, CancellationToken token)
        {
            var normalized = NormalizeCode(code);
            if (string.IsNullOrEmpty(normalized))
            {
                return null;
            }

            var url = $"https://www.javdatabase.com/movies/{normalized.ToLowerInvariant()}/";
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36");
            using var response = await HttpClient.SendAsync(request, token).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            var html = await response.Content.ReadAsStringAsync(token).ConfigureAwait(false);
            return ParseDetail(html, normalized);
        }

        private static IElement? FieldRow(IDocument document, string label)
        {
            return document.QuerySelectorAll("p.mb-1")
                .FirstOrDefault(p => p.TextContent.TrimStart().StartsWith(label + ":", StringComparison.OrdinalIgnoreCase));
        }

        private static string? FieldText(IDocument document, string label)
        {
            var row = FieldRow(document, label);
            if (row is null)
            {
                return null;
            }

            var text = row.TextContent.Trim();
            return text.Length > label.Length + 1 ? text.Substring(label.Length + 1).Trim() : null;
        }

        private static IEnumerable<string> FieldLinks(IDocument document, string label)
        {
            var row = FieldRow(document, label);
            if (row is null)
            {
                return Array.Empty<string>();
            }

            return row.QuerySelectorAll("a")
                .Select(a => a.TextContent.Trim())
                .Where(t => t.Length > 0)
                .ToArray();
        }
    }
}
```

- [ ] **Step 4: Run the tests to verify they pass**

Run: `dotnet test Tests/Tests.csproj --filter "FullyQualifiedName~JavdatabaseClientTest"`
Expected: 7 passed (4 code-normalization cases + 3 parse tests; the explicit live test is not run).

- [ ] **Step 5: Commit**

```bash
git add JellyfinJav/Api/JavdatabaseClient.cs Tests/JavdatabaseClientTest.cs
git commit -m "feat: add Javdatabase scraping client"
```

---

### Task 4: Javdatabase providers and catalog wiring

**Files:**
- Create: `JellyfinJav/Providers/Javdatabase/JavdatabaseProvider.cs`
- Create: `JellyfinJav/Providers/Javdatabase/JavdatabaseExternalId.cs`
- Create: `JellyfinJav/Providers/Javdatabase/JavdatabaseImageProvider.cs`
- Modify: `JellyfinJav/Providers/Utility.cs` (add `NormalizeActressName`)
- Modify: `JellyfinJav/Providers/R18/R18Provider.cs` (use the shared helper)
- Modify: `JellyfinJav/ProviderConfig.cs` (default list)
- Modify: `JellyfinJav/config_page.html` (catalog)
- Modify: `README.md` (provider list)
- Test: none new (provider mapping is exercised by the build; network behavior is covered by Task 3's explicit live test)

**Interfaces:**
- Consumes: `JavdatabaseClient.LoadVideo`, `JavdatabaseClient.NormalizeCode`, `Video` from Task 3.
- Produces:
  - `JavdatabaseProvider(ILogger<JavdatabaseProvider> logger)`
  - Provider key `Javdatabase`, order 100.

- [ ] **Step 1: Share the actress name normalization**

In `JellyfinJav/Providers/Utility.cs`, add:

```csharp
        /// <summary>Applies the plugin's configured actress name order.</summary>
        /// <param name="name">The actress name as returned by the source.</param>
        /// <returns>The name in the configured order.</returns>
        public static string NormalizeActressName(string name)
        {
            if (Plugin.Instance?.Configuration.ActressNameOrder == ActressNameOrder.LastFirst)
            {
                return string.Join(" ", name.Split(' ').Reverse());
            }

            return name;
        }
```

In `JellyfinJav/Providers/R18/R18Provider.cs`, delete the private `NormalizeActressName` method and change its call site to `Utility.NormalizeActressName(actress)`.

- [ ] **Step 2: Implement the metadata provider**

Create `JellyfinJav/Providers/Javdatabase/JavdatabaseProvider.cs`:

```csharp
namespace JellyfinJav.Providers.JavdatabaseProvider
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Jellyfin.Data.Enums;
    using JellyfinJav.Api;
    using MediaBrowser.Controller.Entities.Movies;
    using MediaBrowser.Controller.Providers;
    using MediaBrowser.Model.Entities;
    using MediaBrowser.Model.Providers;
    using Microsoft.Extensions.Logging;

    /// <summary>The provider for Javdatabase videos.</summary>
    public class JavdatabaseProvider : IRemoteMetadataProvider<Movie, MovieInfo>, IHasOrder
    {
        private static readonly HttpClient HttpClient = new HttpClient();
        private readonly ILogger<JavdatabaseProvider> logger;

        /// <summary>Initializes a new instance of the <see cref="JavdatabaseProvider"/> class.</summary>
        /// <param name="logger">The logger.</param>
        public JavdatabaseProvider(ILogger<JavdatabaseProvider> logger)
        {
            this.logger = logger;
        }

        /// <inheritdoc />
        public string Name => "Javdatabase";

        /// <inheritdoc />
        public int Order => 100;

        /// <inheritdoc />
        public async Task<MetadataResult<Movie>> GetMetadata(MovieInfo info, CancellationToken cancelToken)
        {
            var video = await Lookup(info.Name, cancelToken).ConfigureAwait(false);
            if (video is null)
            {
                return new MetadataResult<Movie>();
            }

            var value = video.Value;
            var item = new Movie
            {
                OriginalTitle = info.Name,
                Name = Utility.CreateVideoDisplayName(value),
                PremiereDate = value.ReleaseDate,
                ProviderIds = new Dictionary<string, string> { { "Javdatabase", value.Id } },
                Genres = value.Genres.ToArray(),
            };

            if (!string.IsNullOrEmpty(value.Studio))
            {
                item.Studios = new[] { value.Studio! };
            }

            var result = new MetadataResult<Movie>
            {
                Item = item,
                HasMetadata = true,
            };

            result.People.AddRange(value.Actresses.Select(a => new PersonInfo
            {
                Name = Utility.NormalizeActressName(a),
                Type = PersonKind.Actor,
            }));

            if (!string.IsNullOrEmpty(value.Cover))
            {
                result.RemoteImages.Add(new RemoteImageInfo
                {
                    ProviderName = this.Name,
                    Type = ImageType.Primary,
                    Url = value.Cover,
                });
            }

            return result;
        }

        /// <inheritdoc />
        public async Task<IEnumerable<RemoteSearchResult>> GetSearchResults(MovieInfo info, CancellationToken cancelToken)
        {
            var video = await Lookup(info.Name, cancelToken).ConfigureAwait(false);
            if (video is null)
            {
                return Array.Empty<RemoteSearchResult>();
            }

            return new[]
            {
                new RemoteSearchResult
                {
                    Name = video.Value.Code,
                    ProviderIds = new Dictionary<string, string> { { "Javdatabase", video.Value.Id } },
                    ImageUrl = video.Value.Cover,
                },
            };
        }

        /// <inheritdoc />
        public async Task<HttpResponseMessage> GetImageResponse(string url, CancellationToken cancelToken)
        {
            return await HttpClient.GetAsync(url, cancelToken).ConfigureAwait(false);
        }

        private static Task<Video?> Lookup(string name, CancellationToken cancelToken)
        {
            var code = Utility.ExtractCodeFromFilename(name);
            return JavdatabaseClient.LoadVideo(code, cancelToken);
        }
    }
}
```

Note: `Utility` lives in namespace `JellyfinJav.Providers`, so add `using JellyfinJav.Providers;` to the file above the namespace or inside. Add it inside the namespace block with the other usings.

- [ ] **Step 3: Implement the external id**

Create `JellyfinJav/Providers/Javdatabase/JavdatabaseExternalId.cs`:

```csharp
namespace JellyfinJav.Providers.JavdatabaseProvider
{
    using MediaBrowser.Controller.Entities.Movies;
    using MediaBrowser.Controller.Providers;
    using MediaBrowser.Model.Entities;
    using MediaBrowser.Model.Providers;

    /// <summary>External ID for a Javdatabase video.</summary>
    public class JavdatabaseExternalId : IExternalId
    {
        /// <inheritdoc />
        public string ProviderName => "Javdatabase";

        /// <inheritdoc />
        public string Key => "Javdatabase";

        /// <inheritdoc />
        public string UrlFormatString => "https://www.javdatabase.com/movies/{0}/";

        /// <inheritdoc />
        public ExternalIdMediaType? Type => ExternalIdMediaType.Movie;

        /// <inheritdoc />
        public bool Supports(IHasProviderIds item)
        {
            return item is Movie;
        }
    }
}
```

- [ ] **Step 4: Implement the image provider**

Create `JellyfinJav/Providers/Javdatabase/JavdatabaseImageProvider.cs`:

```csharp
namespace JellyfinJav.Providers.JavdatabaseProvider
{
    using System;
    using System.Collections.Generic;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using JellyfinJav.Api;
    using MediaBrowser.Controller.Entities;
    using MediaBrowser.Controller.Entities.Movies;
    using MediaBrowser.Controller.Providers;
    using MediaBrowser.Model.Entities;
    using MediaBrowser.Model.Providers;

    /// <summary>The provider for Javdatabase video covers.</summary>
    public class JavdatabaseImageProvider : IRemoteImageProvider, IHasOrder
    {
        private static readonly HttpClient HttpClient = new HttpClient();

        /// <inheritdoc />
        public string Name => "Javdatabase";

        /// <inheritdoc />
        public int Order => 100;

        /// <inheritdoc />
        public async Task<IEnumerable<RemoteImageInfo>> GetImages(BaseItem item, CancellationToken cancelToken)
        {
            var id = item.GetProviderId("Javdatabase");
            if (string.IsNullOrEmpty(id))
            {
                return Array.Empty<RemoteImageInfo>();
            }

            var video = await JavdatabaseClient.LoadVideo(id, cancelToken).ConfigureAwait(false);
            if (video is null || string.IsNullOrEmpty(video.Value.Cover))
            {
                return Array.Empty<RemoteImageInfo>();
            }

            return new[]
            {
                new RemoteImageInfo
                {
                    ProviderName = this.Name,
                    Type = ImageType.Primary,
                    Url = video.Value.Cover,
                },
            };
        }

        /// <inheritdoc />
        public async Task<HttpResponseMessage> GetImageResponse(string url, CancellationToken cancelToken)
        {
            return await HttpClient.GetAsync(url, cancelToken).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public IEnumerable<ImageType> GetSupportedImages(BaseItem item)
        {
            return new[] { ImageType.Primary };
        }

        /// <inheritdoc />
        public bool Supports(BaseItem item) => item is Movie;
    }
}
```

- [ ] **Step 5: Add Javdatabase to the catalog and defaults**

In `JellyfinJav/ProviderConfig.cs`, in the `mergedVideo` defaults list, after the R18 entry:

```csharp
                    new ProviderSetting { Key = "Javdatabase", Enabled = true },
```

In `JellyfinJav/config_page.html`, in `providerCatalog.video` after the R18 entry:

```javascript
                    { key: 'Javdatabase', display: 'Javdatabase', description: 'English title, studio, genres, actresses, release date, cover' },
```

In `README.md`, add `* Javdatabase (Videos)` to the Metadata Providers list.

- [ ] **Step 6: Build the plugin**

Run: `dotnet build JellyfinJav/JellyfinJav.csproj --configuration Release`
Expected: `Build succeeded` with 0 errors.

- [ ] **Step 7: Commit**

```bash
git add JellyfinJav/Providers/Javdatabase JellyfinJav/Providers/Utility.cs JellyfinJav/Providers/R18/R18Provider.cs JellyfinJav/ProviderConfig.cs JellyfinJav/config_page.html README.md
git commit -m "feat: add Javdatabase movie metadata and image providers"
```

---

### Task 5: Full verification

**Files:**
- No code changes expected.

- [ ] **Step 1: Build the whole solution**

Run: `dotnet build JellyfinJav.sln --configuration Release`
Expected: `Build succeeded`, 0 errors.

- [ ] **Step 2: Run all deterministic tests**

Run: `dotnet test Tests/Tests.csproj --filter "FullyQualifiedName~JavdatabaseClientTest|FullyQualifiedName~FlareSolverrClientTest|FullyQualifiedName~R18ClientFetchTest"`
Expected: all pass, 0 failed.

- [ ] **Step 3: Optionally run the live Javdatabase check**

Run: `dotnet test Tests/Tests.csproj --filter "FullyQualifiedName~LoadVideo_Live"` after removing the `[Explicit]` attribute, or run it from the IDE with explicit tests enabled.
Expected: passes against javdatabase.com for `NKKD-119`.

- [ ] **Step 4: Confirm the R18 behavior on the server**

With the built plugin installed and no FlareSolverr configured, requesting metadata for `NKKD-119` must log the Cloudflare block line instead of `No results found`. With `FlareSolverrUrl` set to a running FlareSolverr, the lookup must return metadata.

- [ ] **Step 5: Commit any fixes found during verification**

```bash
git status --short
# if verification required changes:
git add -A
git commit -m "test: verify FlareSolverr and Javdatabase integration"
```
