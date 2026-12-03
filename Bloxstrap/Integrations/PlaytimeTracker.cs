namespace Bloxstrap.Integrations
{
    public class PlaytimeTracker
    {
        private readonly ActivityWatcher _activityWatcher;

        public PlaytimeTracker(ActivityWatcher activityWatcher)
        {
            _activityWatcher = activityWatcher;
            _activityWatcher.OnGameLeave += (_, _) => Task.Run(() => RecordAsync(_activityWatcher.History.First()));
        }

        private static async Task RecordAsync(ActivityData session)
        {
            const string LOG_IDENT = "PlaytimeTracker::Record";

            if (session.TimeLeft is null || session.UniverseId == 0)
                return;

            var duration = session.TimeLeft.Value - session.TimeJoined;

            // failed joins and instant kicks would otherwise create empty 0m entries
            if (duration.TotalSeconds < 30)
                return;

            if (UniverseDetails.LoadFromCache(session.UniverseId) is null)
                await UniverseDetails.FetchSingle(session.UniverseId);

            string? name = UniverseDetails.LoadFromCache(session.UniverseId)?.Data?.Name;

            // re-read from disk so another Roblox instance's watcher isn't overwritten
            App.Playtime.Load(false);

            if (!App.Playtime.Prop.Games.TryGetValue(session.UniverseId, out var entry))
                App.Playtime.Prop.Games[session.UniverseId] = entry = new();

            if (!string.IsNullOrEmpty(name))
                entry.Name = name;

            entry.Seconds += (long)duration.TotalSeconds;
            entry.LastPlayed = session.TimeLeft.Value;

            // a teleport (lobby -> match) continues the same sitting, so it adds time but not a session
            if (!session.IsTeleport)
                entry.Sessions++;

            App.Playtime.Save();

            App.Logger.WriteLine(LOG_IDENT, $"Recorded {(int)duration.TotalSeconds}s for universe {session.UniverseId}");
        }
    }
}
