namespace JellyfinJav.Api
{
    using System;
    using System.Collections.Generic;
    using System.Net.Http;
    using System.Text.RegularExpressions;
    using System.Threading.Tasks;
    using AngleSharp;
    using AngleSharp.Dom;

    /// <summary>
    /// Web scraping client for jav321.com.
    /// 
    /// Note: Jav321.com is a JavaScript-based single-page application (SPA).
    /// Server-side rendering returns the same home page HTML for all URLs.
    /// Search and detail functionality is handled client-side via JavaScript.
    /// 
    /// This client extracts available static metadata from the home page,
    /// particularly DMM poster image URLs and video codes.
    /// </summary>
    public class Jc321Client
    {
        private static readonly HttpClient httpClient = new HttpClient();
        private static readonly IBrowsingContext context = BrowsingContext.New();

        /// <summary>
        /// Fetches the jav321 home page and extracts available video codes and poster images.
        /// </summary>
        /// <returns>A list of actress results extracted from the home page.</returns>
        public async Task<IEnumerable<ActressResult>> GetHomePageActresses()
        {
            var response = await httpClient.GetAsync("https://jav321.com/").ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                return Array.Empty<ActressResult>();
            }

            var html = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            var doc = await context.OpenAsync(req => req.Content(html)).ConfigureAwait(false);

            var actresses = new List<ActressResult>();

            // Extract DMM poster image URLs from the home page
            // Images follow pattern: /digital/video/CODE/cODEps.jpg
            var imageElements = doc.QuerySelectorAll("img[src*='pics.dmm.co.jp'][src*='/digital/video/']");

            foreach (var img in imageElements)
            {
                var src = img.GetAttribute("src");
                if (src == null) continue;

                // Extract video code from URL like https://pics.dmm.co.jp/digital/video/cawb00056/cawb00056ps.jpg
                var codeMatch = Regex.Match(src, @"/digital/video/([^/]+)/");
                if (codeMatch.Success)
                {
                    var code = codeMatch.Groups[1].Value;
                    // Construct the poster URL
                    var posterUrl = "https://pics.dmm.co.jp/digital/video/" + code + "/" + code + "ps.jpg";

                    actresses.Add(new ActressResult
                    {
                        Name = code,
                        Id = code,
                        Cover = posterUrl,
                    });
                }
            }

            return actresses;
        }

        /// <summary>
        /// Searches for videos by code on jav321.com.
        /// <para>Note: Due to jav321.com's SPA architecture, search results are rendered</para>
        /// <para>client-side. This method currently returns empty results since the site</para>
        /// <para>does not expose a server-side JSON API for search.</para>
        /// </summary>
        /// <param name="searchName">The video code to search for (e.g., "FSDSS-672").</param>
        /// <returns>An empty enumeration - search requires JavaScript execution.</returns>
        public async Task<IEnumerable<ActressResult>> Search(string searchName)
        {
            // Jav321.com SPA: search is client-side rendered, no server-side API
            return Array.Empty<ActressResult>();
        }

        /// <summary>
        /// Loads video details by code.
        /// <para>Note: Similar to search, jav321.com's SPA architecture means</para>
        /// <para>detailed video metadata is rendered client-side.</para>
        /// </summary>
        /// <param name="id">The video code to load.</param>
        /// <returns>Null - detailed metadata requires JavaScript execution.</returns>
        public async Task<Actress?> LoadVideo(string id)
        {
            // Jav321.com SPA: detailed video page is client-side rendered
            return null;
        }
    }
}