using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;

using Microsoft.Win32;

using CommunityToolkit.Mvvm.Input;

namespace Bloxstrap.UI.ViewModels.Settings
{
    public class PackItem
    {
        public string Id { get; init; } = "";

        public string Name { get; init; } = "";

        public string Details { get; init; } = "";

        /// <summary>
        /// 0 = the default list, otherwise the universe ID of the game profile being edited
        /// </summary>
        public long ProfileId { get; init; }

        public Action? Changed { get; init; }

        // toggles take effect on the next Roblox launch, when PackManager.SyncAsync runs
        public bool Enabled
        {
            get => PacksViewModel.GetList(App.Packs.Prop, ProfileId).Contains(Id);
            set
            {
                App.Packs.Load(false);
                var state = App.Packs.Prop;

                // first edit of a game starts its profile from the current default packs
                if (ProfileId != 0 && !state.GameProfiles.ContainsKey(ProfileId))
                    state.GameProfiles[ProfileId] = new List<string>(state.Enabled);

                var list = PacksViewModel.GetList(state, ProfileId);
                list.Remove(Id);

                if (value)
                    list.Add(Id); // most recently enabled wins conflicts

                App.Packs.Save();
                Changed?.Invoke();
            }
        }
    }

    public class ProfileOption
    {
        public long Id { get; init; }

        public string Name { get; init; } = "";
    }

    public class PacksViewModel : NotifyPropertyChangedViewModel
    {
        public ObservableCollection<PackItem> Items { get; } = new();

        public Visibility EmptyVisibility => Items.Any() ? Visibility.Collapsed : Visibility.Visible;

        public List<ProfileOption> Profiles { get; } = new();

        private ProfileOption _selectedProfile = null!;
        public ProfileOption SelectedProfile
        {
            get => _selectedProfile;
            set
            {
                _selectedProfile = value ?? Profiles[0];
                Refresh();
            }
        }

        public bool HasGameProfile => SelectedProfile.Id != 0 && App.Packs.Prop.GameProfiles.ContainsKey(SelectedProfile.Id);

        public Visibility UseDefaultVisibility => HasGameProfile ? Visibility.Visible : Visibility.Collapsed;

        public string ProfileStatus => SelectedProfile.Id == 0
            ? "Used for every game that doesn't have its own packs."
            : HasGameProfile
                ? "This game uses its own packs when you join it from a website, friend or invite link. Games picked inside the Roblox app use the default packs."
                : "This game uses the default packs. Change a toggle to give it its own (applies when joining from a website, friend or invite link).";

        public ICommand UseDefaultCommand => new RelayCommand(UseDefault);

        /// <summary>
        /// The pack list a profile shows: a game without its own profile shows the defaults it would get
        /// </summary>
        public static List<string> GetList(PackState state, long profileId) =>
            profileId != 0 && state.GameProfiles.TryGetValue(profileId, out var list) ? list : state.Enabled;

        public ICommand ImportCommand => new RelayCommand(Import);

        public ICommand OpenFolderCommand => new RelayCommand(OpenFolder);

        public ICommand RestoreCommand => new RelayCommand(Restore);

        public ICommand RemoveCommand => new RelayCommand<PackItem>(Remove);

        public PacksViewModel()
        {
            App.Packs.Load(false);
            App.Playtime.Load(false);

            // games to pick from: everything played through Ghoststrap (named via playtime stats), plus any existing profiles
            Profiles.Add(new ProfileOption { Id = 0, Name = "All games (default)" });

            var games = App.Playtime.Prop.Games.ToDictionary(x => x.Key, x => string.IsNullOrEmpty(x.Value.Name) ? $"Universe {x.Key}" : x.Value.Name);

            foreach (long id in App.Packs.Prop.GameProfiles.Keys)
                games.TryAdd(id, $"Universe {id}");

            Profiles.AddRange(games.OrderBy(x => x.Value).Select(x => new ProfileOption { Id = x.Key, Name = x.Value }));

            SelectedProfile = Profiles[0];
        }

        private void Refresh()
        {
            Items.Clear();

            foreach (var (id, info) in PackManager.GetPacks())
            {
                string details = string.Join(" · ", new[] { info.Type, string.IsNullOrEmpty(info.Author) ? "" : $"by {info.Author}" }.Where(x => x != ""));
                Items.Add(new PackItem { Id = id, Name = string.IsNullOrEmpty(info.Name) ? id : info.Name, Details = details, ProfileId = SelectedProfile.Id, Changed = OnProfileChanged });
            }

            OnPropertyChanged(nameof(EmptyVisibility));
            OnPropertyChanged(nameof(SelectedProfile));
            OnProfileChanged();
        }

        private void OnProfileChanged()
        {
            OnPropertyChanged(nameof(UseDefaultVisibility));
            OnPropertyChanged(nameof(ProfileStatus));
        }

        private void UseDefault()
        {
            App.Packs.Load(false);
            App.Packs.Prop.GameProfiles.Remove(SelectedProfile.Id);
            App.Packs.Save();
            Refresh();
        }

        private void Import()
        {
            var dialog = new OpenFileDialog { Filter = "Ghoststrap pack (*.zip)|*.zip" };

            if (dialog.ShowDialog() != true)
                return;

            try
            {
                string name = PackManager.Import(dialog.FileName);
                Refresh();
                Frontend.ShowMessageBox($"Imported '{name}'. Turn it on below; it applies the next time you launch Roblox.", MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("PacksViewModel::Import", ex);
                Frontend.ShowMessageBox($"Couldn't import this pack.\n\n{ex.Message}", MessageBoxImage.Error);
            }
        }

        private void OpenFolder()
        {
            Directory.CreateDirectory(PackManager.Folder);
            Process.Start("explorer.exe", PackManager.Folder);
        }

        private void Restore()
        {
            App.Packs.Load(false);
            App.Packs.Prop.Enabled.Clear();
            App.Packs.Prop.GameProfiles.Clear(); // otherwise a game profile would put packs back on its next join
            App.Packs.Save();
            Refresh();

            Frontend.ShowMessageBox("All packs are off and every per-game profile is cleared. Roblox's original files come back the next time you launch Roblox.", MessageBoxImage.Information);
        }

        private void Remove(PackItem? item)
        {
            if (item is null)
                return;

            if (Frontend.ShowMessageBox($"Delete the pack '{item.Name}'? This removes its files from your computer.", MessageBoxImage.Warning, MessageBoxButton.YesNo) != MessageBoxResult.Yes)
                return;

            PackManager.Remove(item.Id);
            Refresh();
        }
    }
}
