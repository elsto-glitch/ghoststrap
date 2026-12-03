namespace Bloxstrap.Models.Persistable
{
    // Own file (Playtime.json) so the watcher process can save it without racing State.json saves from the settings window
    public class Playtime
    {
        public Dictionary<long, GamePlaytime> Games { get; set; } = new();
    }

    public class GamePlaytime
    {
        public string Name { get; set; } = "";

        // seconds rather than TimeSpan: System.Text.Json on .NET 6 can't serialize TimeSpan
        public long Seconds { get; set; }

        public int Sessions { get; set; }

        public DateTime LastPlayed { get; set; }
    }
}
