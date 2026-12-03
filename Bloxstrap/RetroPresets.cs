namespace Bloxstrap
{
    /// <summary>
    /// Retro graphics looks built only from FastFlags on Roblox's allowlist (others are ignored by the client).
    /// Applied through the FastFlag manager, so they need "Allow Ghoststrap to manage FastFlags" on.
    /// </summary>
    public static class RetroPresets
    {
        public const string Off = "Off";

        private static readonly Dictionary<string, string> Classic = new()
        {
            { "DFFlagTextureQualityOverrideEnabled", "True" },
            { "DFIntTextureQualityOverride", "0" },        // lowest texture resolution
            { "FIntDebugForceMSAASamples", "1" },          // no anti-aliasing: hard pixel edges
            { "DFIntDebugFRMQualityLevelOverride", "1" },  // lowest render quality: no shadows or post effects
            { "FIntFRMMaxGrassDistance", "0" },
            { "FIntFRMMinGrassDistance", "0" }
        };

        public static readonly IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> All = new Dictionary<string, IReadOnlyDictionary<string, string>>
        {
            { "Classic", Classic },
            {
                "Chunky", new Dictionary<string, string>(Classic)
                {
                    // always use the lowest-detail mesh and CSG levels
                    { "DFIntCSGLevelOfDetailSwitchingDistance", "0" },
                    { "DFIntCSGLevelOfDetailSwitchingDistanceL12", "0" },
                    { "DFIntCSGLevelOfDetailSwitchingDistanceL23", "0" },
                    { "DFIntCSGLevelOfDetailSwitchingDistanceL34", "0" },
                    { "FFlagDebugSkyGray", "True" }
                }
            }
        };

        public static IEnumerable<string> Names => All.Keys.Prepend(Off);

        /// <summary>
        /// The preset whose flags are all set exactly, or Off
        /// </summary>
        public static string Current =>
            All.Where(p => p.Value.All(f => App.FastFlags.GetValue(f.Key) == f.Value))
               .OrderByDescending(p => p.Value.Count) // Chunky contains Classic, prefer the fuller match
               .Select(p => p.Key)
               .FirstOrDefault() ?? Off;

        public static void Apply(string name)
        {
            // take off only flags still at a preset's value, so a user's own setting for the same flag survives
            foreach (var preset in All.Values)
                foreach (var (flag, value) in preset)
                    if (App.FastFlags.GetValue(flag) == value)
                        App.FastFlags.SetValue(flag, null);

            if (All.TryGetValue(name, out var flags))
                foreach (var (flag, value) in flags)
                    App.FastFlags.SetValue(flag, value);
        }
    }
}
