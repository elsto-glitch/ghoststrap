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

        // toggles take effect on the next Roblox launch, when PackManager.Sync runs
        public bool Enabled
        {
            get => App.Packs.Prop.Enabled.Contains(Id);
            set
            {
                App.Packs.Load(false);
                App.Packs.Prop.Enabled.Remove(Id);

                if (value)
                    App.Packs.Prop.Enabled.Add(Id); // most recently enabled wins conflicts

                App.Packs.Save();
            }
        }
    }

    public class PacksViewModel : NotifyPropertyChangedViewModel
    {
        public ObservableCollection<PackItem> Items { get; } = new();

        public Visibility EmptyVisibility => Items.Any() ? Visibility.Collapsed : Visibility.Visible;

        public ICommand ImportCommand => new RelayCommand(Import);

        public ICommand OpenFolderCommand => new RelayCommand(OpenFolder);

        public ICommand RestoreCommand => new RelayCommand(Restore);

        public ICommand RemoveCommand => new RelayCommand<PackItem>(Remove);

        public PacksViewModel()
        {
            App.Packs.Load(false);
            Refresh();
        }

        private void Refresh()
        {
            Items.Clear();

            foreach (var (id, info) in PackManager.GetPacks())
            {
                string details = string.Join(" · ", new[] { info.Type, string.IsNullOrEmpty(info.Author) ? "" : $"by {info.Author}" }.Where(x => x != ""));
                Items.Add(new PackItem { Id = id, Name = string.IsNullOrEmpty(info.Name) ? id : info.Name, Details = details });
            }

            OnPropertyChanged(nameof(EmptyVisibility));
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
            App.Packs.Save();
            Refresh();

            Frontend.ShowMessageBox("All packs are off. Roblox's original files come back the next time you launch Roblox.", MessageBoxImage.Information);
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
