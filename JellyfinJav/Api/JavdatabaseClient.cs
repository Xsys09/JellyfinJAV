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
