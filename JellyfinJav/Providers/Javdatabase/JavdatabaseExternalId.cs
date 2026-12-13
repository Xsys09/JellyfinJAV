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
