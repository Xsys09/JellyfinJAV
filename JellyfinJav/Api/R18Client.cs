namespace JellyfinJav.Api
{
    using AngleSharp;
    using AngleSharp.Dom;
    using AngleSharp.Html.Dom;
    using AngleSharp.Io;
    using MediaBrowser.Controller.Entities;
    using MediaBrowser.Controller.Entities.Movies;
    using Newtonsoft.Json;
    using Newtonsoft.Json.Linq;
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Reflection.Metadata;
    using System.Text.Json;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Microsoft.Extensions.Logging;

    /// <summary>A web scraping client for r18.com.</summary>
    public static class R18Client
    {
        private static readonly IDictionary<string, string> CensoredWords = new Dictionary<string, string>
        {
            { "S***e", "Slave" },
            { "S*********l", "School Girl" },
            { "S********l", "Schoolgirl" },
            { "Sch**l", "School" },
            { "F***e", "Force" },
            { "F*****g", "Forcing" },
            { "P****h", "Punish" },
            { "M****t", "Molest" },
            { "S*****t", "Student" },
            { "T*****e", "Torture" },
            { "D**g", "Drug" },
            { "H*******e", "Hypnotize" },
            { "C***d", "Child" },
            { "V*****e", "Violate" },
            { "Y********l", "Young Girl" },
            { "A*****t", "Assault" },
            { "D***king", "Drinking" },
            { "D***k", "Drunk" },
            { "V*****t", "Violent" },
            { "S******g", "Sleeping" },
            { "R**e", "Rape" },
            { "R****g", "Raping" },
            { "S**t", "Scat" },
            { "K****r", "Killer" },
            { "H*******m", "Hypnotism" },
            { "G*******g", "Gangbang" },
            { "C*ck", "Cock" },
            { "K*ds", "Kids" },
            { "K****p", "Kidnap" },
            { "A****p", "Asleep" },
            { "U*********s", "Unconscious" },
            { "D******e", "Disgrace" },
            { "P********t", "Passed Out" },
            { "M************n", "Mother And Son" },
        };

        private static readonly HttpClient HttpClient = new HttpClient();
        private static readonly IBrowsingContext Context = BrowsingContext.New();

        /// <summary>Searches for a video by jav code.</summary>
        /// <param name="searchCode">The jav code. Ex: ABP-001.</param>
        /// <param name="logger">Optional logger.</param>
        /// <param name="flareSolverrUrl">Optional FlareSolverr base URL.</param>
        /// <returns>A list of every matched video.</returns>
        public static async Task<IEnumerable<VideoResult>> Search(string searchCode, ILogger? logger = null, string? flareSolverrUrl = null)
        {
            var videos = new List<VideoResult>();
            using var client = CreateDirectClient();
            var jsonContent = await GetStringAsync($"https://r18.dev/videos/vod/movies/detail/-/dvd_id={searchCode}/json", client, logger, CancellationToken.None, flareSolverrUrl).ConfigureAwait(false);

            if (string.IsNullOrEmpty(jsonContent))
            {
                return videos;
            }

            try
            {
                var jsonObject = JObject.Parse(jsonContent);
                var contentId = jsonObject["content_id"]?.ToString();
                var large2Url = (jsonObject["images"] as JObject)?["jacket_image"]?["large2"]?.ToString();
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
            catch (Newtonsoft.Json.JsonException ex)
            {
                logger?.LogWarning(ex, "[JellyfinJav] R18 - Could not parse search response for {Code}", searchCode);
            }

            return videos;
        }

        /// <summary>Searches for a video by jav code, and returns the first result.</summary>
        /// <param name="searchCode">The jav code. Ex: ABP-001.</param>
        /// <param name="logger">Optional logger.</param>
        /// <param name="flareSolverrUrl">Optional FlareSolverr base URL.</param>
        /// <returns>The parsed video.</returns>
        public static async Task<Video?> SearchFirst(string searchCode, ILogger? logger = null, string? flareSolverrUrl = null)
        {
            var results = await Search(searchCode, logger, flareSolverrUrl).ConfigureAwait(false);

            if (results.Any())
            {
                return await LoadVideo(results.First().Id, logger, flareSolverrUrl).ConfigureAwait(false);
            }

            return null;
        }

        /// <summary>Loads a video by id.</summary>
        /// <param name="id">The r18.dev unique video identifier.</param>
        /// <param name="logger">Optional logger.</param>
        /// <param name="flareSolverrUrl">Optional FlareSolverr base URL.</param>
        /// <returns>The parsed video.</returns>
        public static async Task<Video?> LoadVideo(string id, ILogger? logger = null, string? flareSolverrUrl = null)
        {
            using var client = CreateDirectClient();
            var jsonContent = await GetStringAsync($"https://r18.dev/videos/vod/movies/detail/-/combined={id}/json", client, logger, CancellationToken.None, flareSolverrUrl).ConfigureAwait(false);
            if (string.IsNullOrEmpty(jsonContent))
            {
                return null;
            }

            try
            {
                var json = JObject.Parse(jsonContent);

                string code = json["dvd_id"]?.ToString() ?? "N/A";
                string title = json["title_en"]?.ToString() ?? "N/A";
                var actresses = (json["actresses"] as JArray)?.Select(c => (c as JObject)?["name_romaji"]?.ToString()).Where(n => !string.IsNullOrEmpty(n)).Select(n => n!) ?? Enumerable.Empty<string>();
                var genres = (json["categories"] as JArray)?.Select(c => (c as JObject)?["name_en"]?.ToString()).Where(n => !string.IsNullOrEmpty(n)).Select(n => n!) ?? Enumerable.Empty<string>();
                string? studio = json["label_name_en"]?.ToString();
                string? cover = json["jacket_full_url"]?.ToString();
                string? boxArt = cover?.Replace("pl.jpg", "ps.jpg");
                DateTime? releaseDate = DateTime.TryParseExact(
                    json["release_date"]?.ToString(),
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out var parsedDate)
                    ? parsedDate
                    : null;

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
            catch (Newtonsoft.Json.JsonException ex)
            {
                logger?.LogWarning(ex, "[JellyfinJav] R18 - Could not parse video response for {Id}", id);
                return null;
            }
        }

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

        internal static async Task<string?> GetStringAsync(string url, HttpClient directClient, ILogger? logger, CancellationToken token, string? flareSolverrUrl = null)
        {
            if (!string.IsNullOrWhiteSpace(flareSolverrUrl))
            {
                return await FlareSolverrClient.GetAsync(url, logger, token, flareSolverrUrl, directClient).ConfigureAwait(false);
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

        private static string NormalizeActress(string actress)
        {
            var rx = new Regex(@"^(.+?)( ?\(.+\))?$");
            var match = rx.Match(actress);

            if (!match.Success)
            {
                return actress;
            }

            return match.Groups[1].Value;
        }

        private static string NormalizeTitle(string title, IEnumerable<string> actresses)
        {
            if (actresses.Count() != 1)
            {
                return title;
            }

            string? name = actresses.ElementAt(0);
            var rx = new Regex($"^({name} - )?(.+?)( ?-? {name})?$");
            var match = rx.Match(title);

            if (!match.Success)
            {
                return title;
            }

            return match.Groups[2].Value;
        }

        private static bool NotSaleGenre(string? genre)
        {
            var rx = new Regex(@"\bsale\b", RegexOptions.IgnoreCase);
            var match = rx.Match(genre ?? string.Empty);

            return !match.Success;
        }
    }
}