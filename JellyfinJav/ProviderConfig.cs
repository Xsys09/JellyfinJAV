using System;
using System.Collections.Generic;
using System.Linq;
using JellyfinJav.Api;

namespace JellyfinJav
{
    /// <summary>
    /// Provider configuration singleton, loaded from plugin settings.
    /// Handles initialization, migration of legacy config keys, and provider enable/disable/ordering.
    /// </summary>
    public static class ProviderConfig
    {
        /// <summary>
        /// Initializes the provider config from the plugin configuration, performing migration if needed.
        /// </summary>
        /// <param name="pluginConfig">The plugin configuration from Jellyfin.</summary>
        public static void Initialize(PluginConfiguration pluginConfig)
        {
            // Schema version migration
            if (pluginConfig.SchemaVersion < 1)
            {
                // Migrate legacy config: if EnableActresses is true and VideoProviders is empty,
                // populate with default R18 + Javbus
                if (pluginConfig.EnableActresses && (pluginConfig.VideoProviders == null || !pluginConfig.VideoProviders.Any()))
                {
                    pluginConfig.VideoProviders = new List<ProviderSetting>
                    {
                        new ProviderSetting { Key = "R18", Enabled = true },
                        new ProviderSetting { Key = "Javbus", Enabled = true }
                    };
                }

                // Set schema version to current
                pluginConfig.SchemaVersion = 1;
            }

            // Merge saved provider settings with defaults, preserving user ordering preferences
            var existingVideoProviders = pluginConfig.VideoProviders ?? new List<ProviderSetting>();
            var existingPersonProviders = pluginConfig.PersonProviders ?? new List<ProviderSetting>();

            // Build ordered enabled lists from existing + defaults
            // Use the merge logic that respects user choices
            var mergedVideo = MergeProviderSettings(existingVideoProviders,
                new List<ProviderSetting>
                {
                    new ProviderSetting { Key = "R18", Enabled = true },
                    new ProviderSetting { Key = "Javdatabase", Enabled = true },
                    new ProviderSetting { Key = "Javbus", Enabled = true },
                    new ProviderSetting { Key = "Asianscreens", Enabled = true },
                    new ProviderSetting { Key = "Warashi", Enabled = true }
                });
            var mergedPerson = MergeProviderSettings(existingPersonProviders,
                new List<ProviderSetting>
                {
                    new ProviderSetting { Key = "Asianscreens", Enabled = true },
                    new ProviderSetting { Key = "Warashi", Enabled = true }
                });

            // Store back to plugin config for the UI to read
            pluginConfig.VideoProviders = mergedVideo;
            pluginConfig.PersonProviders = mergedPerson;
        }

        /// <summary>
        /// Merges saved provider settings with catalog defaults.
        /// </summary>
        /// <param name="saved">The saved provider settings from plugin config.</param>
        /// <param name="catalogDefaults">The default provider catalog entries.</param>
        /// <returns>Merged and ordered provider settings.</returns>
        private static List<ProviderSetting> MergeProviderSettings(List<ProviderSetting> saved, List<ProviderSetting> catalogDefaults)
        {
            var result = new List<ProviderSetting>();

            // Index saved settings by key (first occurrence wins)
            var seen = new HashSet<string>();
            foreach (var s in saved)
            {
                if (string.IsNullOrEmpty(s.Key)) continue;
                if (seen.Contains(s.Key)) continue; // duplicate, skip
                seen.Add(s.Key);

                var desc = catalogDefaults.FirstOrDefault(d => d.Key == s.Key);
                if (!string.IsNullOrEmpty(desc.Key))
                {
                    result.Add(new ProviderSetting
                    {
                        Key = s.Key,
                        Enabled = s.Enabled != false,
                        // Assign order based on catalog position + existing count offset
                        Order = result.Count
                    });
                }
                // Unknown keys are silently dropped
            }

            // Append catalog keys that are missing (enabled, at end of catalog order)
            var existingKeys = new HashSet<string>(result.Select(r => r.Key));
            foreach (var d in catalogDefaults)
            {
                if (!existingKeys.Contains(d.Key))
                {
                    result.Add(new ProviderSetting
                    {
                        Key = d.Key,
                        Enabled = d.Enabled,
                        Order = result.Count
                    });
                }
            }

            // Renumber order to 0..n-1
            for (int i = 0; i < result.Count; i++)
            {
                result[i].Order = i;
            }

            return result;
        }
    }
}