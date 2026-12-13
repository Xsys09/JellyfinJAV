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
    using JellyfinJav.Providers;
    using MediaBrowser.Controller.Entities;
    using MediaBrowser.Controller.Entities.Movies;
    using MediaBrowser.Controller.Providers;
    using MediaBrowser.Model.Entities;
    using MediaBrowser.Model.Providers;
    using Microsoft.Extensions.Logging;
    using Video = JellyfinJav.Api.Video;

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
                People = value.Actresses.Select(a => new PersonInfo
                {
                    Name = Utility.NormalizeActressName(a),
                    Type = PersonKind.Actor,
                }).ToList(),
                HasMetadata = true,
            };

            if (!string.IsNullOrEmpty(value.Cover))
            {
                result.RemoteImages.Add((value.Cover!, ImageType.Primary));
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

        private async Task<Video?> Lookup(string name, CancellationToken cancelToken)
        {
            var code = Utility.ExtractCodeFromFilename(name);
            var normalized = string.IsNullOrEmpty(code) ? name : code;
            this.logger.LogInformation("[JellyfinJav] Javdatabase - Searching for {Code}", normalized);
            var video = await JavdatabaseClient.LoadVideo(normalized, cancelToken).ConfigureAwait(false);
            if (video is null)
            {
                this.logger.LogInformation("[JellyfinJav] Javdatabase - No results for {Code}", normalized);
            }

            return video;
        }
    }
}
