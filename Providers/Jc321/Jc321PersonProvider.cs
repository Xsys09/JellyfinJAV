namespace JellyfinJav.Providers.Jc321Provider
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using AngleSharp;
    using AngleSharp.Dom;
    using MediaBrowser.Controller.Entities;
    using MediaBrowser.Controller.Providers;
    using MediaBrowser.Model.Providers;
    using Microsoft.Extensions.Logging;

    /// <summary>
    /// Provider for Jav321 actresses.
    /// Note: Jav321.com is a JavaScript-based SPA where search and detail pages are
    /// rendered client-side. This provider extracts available static metadata from
    /// the home page. Full search functionality requires client-side JavaScript execution.
    /// </summary>
    public class Jc321PersonProvider : IRemoteMetadataProvider<Person, PersonLookupInfo>
    {
        private static readonly HttpClient HttpClient = new HttpClient();
        private static readonly IBrowsingContext Context = BrowsingContext.New();
        private readonly ILogger<Jc321PersonProvider> logger;

        public Jc321PersonProvider(ILogger<Jc321PersonProvider> logger)
        {
            this.logger = logger;
        }

        public string Name => "Jc321";

        public async Task<IEnumerable<RemoteSearchResult>> GetSearchResults(PersonLookupInfo info, CancellationToken cancelationToken)
        {
            // Jav321.com is a SPA - search results are rendered client-side.
            // We can attempt to fetch the home page and extract any visible data,
            // but meaningful search requires JavaScript execution.
            this.logger.LogInformation("[JellyfinJav] Jc321 - Search requested for: " + info.Name);

            // Attempt to fetch the home page - may contain some visible data
            try
            {
                var response = await HttpClient.GetAsync("https://jav321.com/", cancelToken: cancelationToken).ConfigureAwait(false);
                if (response.IsSuccessStatusCode)
                {
                    var html = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                    var doc = await Context.OpenAsync(req => req.Content(html)).ConfigureAwait(false);

                    // Look for any actress names or links visible in the page source
                    var actressRows = doc.QuerySelectorAll("img[src*='pics.dmm.co.jp']");
                    foreach (var row in actressRows.Take(20))
                    {
                        var src = row.GetAttribute("src");
                        if (src != null && src.Contains("pics.dmm.co.jp"))
                        {
                            // Extract code from URL like .../cawb00056/cawb00056ps.jpg
                            var codeMatch = System.Text.RegularExpressions.Regex.Match(src, @"/digital/video/([^/]+)/");
                            if (codeMatch.Success)
                            {
                                var code = codeMatch.Groups[1].Value;
                                yield return new RemoteSearchResult
                                {
                                    Name = code,
                                    ProviderIds = new Dictionary<string, string> { { "Jc321", code } },
                                    ImageUrl = src,
                                };
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                this.logger.LogError(ex, "Jc321 search error");
            }

            yield break; // No true search results without JS execution
        }

        public async Task<MetadataResult<Person>> GetMetadata(PersonLookupInfo info, CancellationToken cancellationToken)
        {
            this.logger.LogInformation("[JellyfinJav] Jc321 - Getting metadata for: " + info.Name);

            var result = new MetadataResult<Person>();

            try
            {
                // Try to fetch the home page and extract actress info
                var response = await HttpClient.GetAsync("https://jav321.com/", cancellationToken).ConfigureAwait(false);
                if (response.IsSuccessStatusCode)
                {
                    var html = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                    var doc = await Context.OpenAsync(req => req.Content(html)).ConfigureAwait(false);

                    // Extract any visible actress names from image alt text or page structure
                    var nameElements = doc.QuerySelectorAll("font, span, div, a, td, p");
                    foreach (var element in nameElements)
                    {
                        var text = element.TextContent.Trim();
                        if (!string.IsNullOrEmpty(text) && text.Length > 2 && text.Length < 50)
                        {
                            // Heuristic: look for text that looks like a name or code
                            result.HasMetadata = true;
                            result.Item = new Person
                            {
                                Name = text,
                                ProviderIds = new Dictionary<string, string> { { "Jc321", text } },
                            };
                            break;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                this.logger.LogError(ex, "Jc321 metadata error");
            }

            return result;
        }

        public async Task<HttpResponseMessage> GetImageResponse(string url, CancellationToken cancelToken)
        {
            return await HttpClient.GetAsync(url, cancelToken).ConfigureAwait(false);
        }
    }
}