namespace JellyfinJav.Providers.Jc321Provider
{
    using MediaBrowser.Controller.Providers;
    using MediaBrowser.Model.Providers;

    public class Jc321ExternalId : IHasProviderIds
    {
        public string ProviderName => "Jc321";

        public bool Supports(IHasProviderIds item) => item is Movie || item is Person;
    }
}