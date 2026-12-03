using System.Windows;

namespace Bloxstrap.UI.Elements.Settings.Pages
{
    public partial class StatsPage
    {
        public StatsPage()
        {
            InitializeComponent();

            // the watcher writes Playtime.json from another process, so always read the latest
            App.Playtime.Load(false);

            var games = App.Playtime.Prop.Games
                .OrderByDescending(x => x.Value.Seconds)
                .Select((x, i) => new
                {
                    Title = $"#{i + 1}  " + (string.IsNullOrEmpty(x.Value.Name) ? $"Universe {x.Key}" : x.Value.Name),
                    Summary = $"{FormatTime(x.Value.Seconds)} · {x.Value.Sessions} session{(x.Value.Sessions == 1 ? "" : "s")} · last played {x.Value.LastPlayed:d}"
                })
                .ToList();

            GamesList.ItemsSource = games;
            TotalText.Text = $"Total: {FormatTime(App.Playtime.Prop.Games.Values.Sum(x => x.Seconds))}";
            EmptyText.Visibility = games.Any() ? Visibility.Collapsed : Visibility.Visible;
        }

        private static string FormatTime(long seconds)
        {
            var t = TimeSpan.FromSeconds(seconds);
            return t.TotalHours >= 1 ? $"{(int)t.TotalHours}h {t.Minutes}m" : $"{t.Minutes}m";
        }
    }
}
