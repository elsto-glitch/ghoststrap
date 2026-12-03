namespace Bloxstrap.Models.Persistable
{
    public class PackState
    {
        /// <summary>
        /// Enabled pack folder names. Later entries win when two packs replace the same file.
        /// </summary>
        public List<string> Enabled { get; set; } = new();

        /// <summary>
        /// Per-game pack lists (universe ID -> enabled pack folder names), used instead of Enabled
        /// when Roblox is launched into that game
        /// </summary>
        public Dictionary<long, List<string>> GameProfiles { get; set; } = new();

        /// <summary>
        /// Files the pack manager last wrote into Modifications (relative path -> MD5),
        /// so it removes only its own files and never a user's hand-placed mod
        /// </summary>
        public Dictionary<string, string> Applied { get; set; } = new();
    }

    public class PackInfo
    {
        public string Name { get; set; } = "";

        public string Type { get; set; } = "";

        public string Author { get; set; } = "";
    }
}
