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
                if (!root.TryGetProperty("status", out var status) ||
                    status.ValueKind != JsonValueKind.String ||
                    status.GetString() != "ok")
                {
                    return null;
                }

                if (!root.TryGetProperty("solution", out var solution) ||
                    !solution.TryGetProperty("response", out var response) ||
                    response.ValueKind != JsonValueKind.String)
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

            if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                logger?.LogWarning("[JellyfinJav] FlareSolverr - invalid URL {Url}; expected http(s)://host:port", baseUrl);
                return null;
            }

            try
            {
                using var content = new StringContent(BuildRequestJson(url), Encoding.UTF8, "application/json");
                using var response = await httpClient.PostAsync(uri.ToString().TrimEnd('/') + "/v1", content, token).ConfigureAwait(false);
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
