namespace JellyfinJav
{
    using System.Collections.Generic;
    using MediaBrowser.Model.Plugins;

    /// <summary>
    /// A user's setting for one provider key: enabled flag and order.
    /// </summary>
    public sealed class ProviderSetting
    {
        /// <summary>
        /// Gets or sets the provider key (e.g. "R18", "Javbus").
        /// </summary>
        public string Key { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets whether this provider is enabled.
        /// </summary>
        public bool Enabled { get; set; } = true;

        /// <summary>
        /// Gets or sets the ordering position. Lower = higher priority.
        /// </summary>
        public int Order { get; set; } = 0;
    }

    /// <summary>Represents the ordering of an actress' first and last name.</summary>
    public enum ActressNameOrder
    {
        /// <summary>First - Last / English ordering</summary>
        FirstLast,

        /// <summary>Last - First / Japanese ordering</summary>
        LastFirst,
    }

    /// <summary>Represents what to show in a video's display name.</summary>
    public enum VideoDisplayName
    {
        /// <summary>Ex: ABP-001 The Title of the Video</summary>
        CodeTitle,

        /// <summary>Ex: The Title of the Video</summary>
        Title,
    }

    /// <summary>The Plugin's configuration.</summary>
    public class PluginConfiguration : BasePluginConfiguration
    {
        /// <summary>Gets or sets the actress' name order.</summary>
        public ActressNameOrder ActressNameOrder { get; set; } = ActressNameOrder.LastFirst;

        /// <summary>Gets or sets the video's display name.</summary>
        public VideoDisplayName VideoDisplayName { get; set; } = VideoDisplayName.Title;

        /// <summary>Gets or sets a value indicating whether to enable actress metadata fetching.</summary>
        public bool EnableActresses { get; set; } = true;

        /// <summary>Gets or sets the FlareSolverr base URL. Empty disables FlareSolverr.</summary>
        public string FlareSolverrUrl { get; set; } = string.Empty;

        /// <summary>Gets or sets the list of video provider settings (enabled/disabled/order).</summary>
        public List<ProviderSetting> VideoProviders { get; set; } = new List<ProviderSetting>();

        /// <summary>Gets or sets the list of person provider settings (enabled/disabled/order).</summary>
        public List<ProviderSetting> PersonProviders { get; set; } = new List<ProviderSetting>();

        /// <summary>Gets or sets the schema version for configuration migration.</summary>
        public int SchemaVersion { get; set; } = 1;
    }
}