using System.IO.Compression;

namespace Bloxstrap
{
    /// <summary>
    /// Cosmetic packs: folders of replacement Roblox content files in Packs\&lt;name&gt;, with a pack.json.
    /// Enabled packs are mirrored into Modifications, which the bootstrapper already copies into
    /// Roblox and restores from the original packages when files disappear.
    /// </summary>
    public static class PackManager
    {
        public const string InfoFile = "pack.json";

        private static readonly string[] AllowedRoots = { "content\\", "PlatformContent\\", "ExtraContent\\" };

        // assets only: a pack must never be able to replace Roblox binaries or scripts
        private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".png", ".jpg", ".jpeg", ".tga", ".dds", ".ktx", ".tex",
            ".ogg", ".mp3", ".wav",
            ".ttf", ".otf",
            ".mesh"
        };

        public static string Folder => Path.Combine(Paths.Base, "Packs");

        public static bool IsAllowedFile(string relativePath)
        {
            if (relativePath.Contains("..") || Path.IsPathRooted(relativePath))
                return false;

            return AllowedRoots.Any(x => relativePath.StartsWith(x, StringComparison.OrdinalIgnoreCase))
                && AllowedExtensions.Contains(Path.GetExtension(relativePath));
        }

        public static IEnumerable<(string Id, PackInfo Info)> GetPacks()
        {
            if (!Directory.Exists(Folder))
                yield break;

            foreach (string dir in Directory.GetDirectories(Folder))
            {
                PackInfo? info = null;

                try
                {
                    info = JsonSerializer.Deserialize<PackInfo>(File.ReadAllText(Path.Combine(dir, InfoFile)));
                }
                catch (Exception ex)
                {
                    App.Logger.WriteLine("PackManager::GetPacks", $"Skipping {dir}: {ex.Message}");
                }

                if (info is not null)
                    yield return (Path.GetFileName(dir), info);
            }
        }

        /// <summary>
        /// Extracts a pack zip into the Packs folder. Returns the pack name, or throws with a user-facing message.
        /// </summary>
        public static string Import(string zipPath)
        {
            string id = string.Concat(Path.GetFileNameWithoutExtension(zipPath).Split(Path.GetInvalidFileNameChars()));
            string dest = Path.Combine(Folder, id);

            if (Directory.Exists(dest))
                throw new InvalidOperationException($"A pack named '{id}' is already installed. Remove it first.");

            // ExtractToDirectory rejects entries that would land outside dest (zip slip)
            ZipFile.ExtractToDirectory(zipPath, dest);

            // accept zips that wrap everything in one top-level folder
            string[] dirs = Directory.GetDirectories(dest);
            if (!File.Exists(Path.Combine(dest, InfoFile)) && Directory.GetFiles(dest).Length == 0 && dirs.Length == 1 && File.Exists(Path.Combine(dirs[0], InfoFile)))
            {
                string inner = dirs[0] + ".tmp";
                Directory.Move(dirs[0], inner);
                foreach (string entry in Directory.GetFileSystemEntries(inner))
                    Directory.Move(entry, Path.Combine(dest, Path.GetFileName(entry)));
                Directory.Delete(inner);
            }

            if (!File.Exists(Path.Combine(dest, InfoFile)))
            {
                Directory.Delete(dest, true);
                throw new InvalidOperationException($"This zip has no {InfoFile}, so it isn't a Ghoststrap pack.");
            }

            return GetPacks().First(x => x.Id == id).Info.Name;
        }

        public static void Remove(string id)
        {
            App.Packs.Load(false);
            App.Packs.Prop.Enabled.Remove(id);

            foreach (var profile in App.Packs.Prop.GameProfiles.Values)
                profile.Remove(id);

            App.Packs.Save();

            Directory.Delete(Path.Combine(Folder, id), true);
        }

        /// <summary>
        /// Makes Modifications match the enabled packs, or the game's own profile when launching into a game
        /// that has one. Runs right before the bootstrapper applies modifications.
        /// </summary>
        public static async Task SyncAsync(long? placeId)
        {
            const string LOG_IDENT = "PackManager::Sync";

            App.Packs.Load(false);
            var state = App.Packs.Prop;
            var enabled = state.Enabled;

            // only look the game up when there's a profile it could match
            if (placeId is long id && state.GameProfiles.Any())
            {
                long? universeId = null;

                try
                {
                    universeId = (await Http.GetJson<UniverseIdResponse>(UrlBuilder.BuildApisUrl("universes", $"v1/places/{id}/universe"))).UniverseId;
                }
                catch (Exception ex)
                {
                    App.Logger.WriteLine(LOG_IDENT, $"Couldn't look up the game for place {id}, using default packs");
                    App.Logger.WriteException(LOG_IDENT, ex);
                }

                if (universeId is long universe && state.GameProfiles.TryGetValue(universe, out var profile))
                {
                    App.Logger.WriteLine(LOG_IDENT, $"Using the pack profile for universe {universe}");
                    enabled = profile;
                }
            }

            // 1. take back what we applied last time, unless the user has since replaced that file themselves
            foreach (var (relativePath, hash) in state.Applied)
            {
                string path = Path.Combine(Paths.Modifications, relativePath);

                if (File.Exists(path) && MD5Hash.FromFile(path) == hash)
                    File.Delete(path);
            }

            state.Applied.Clear();

            // 2. apply enabled packs in order, so later packs win conflicts
            foreach (string packId in enabled)
            {
                string packDir = Path.Combine(Folder, packId);

                if (!Directory.Exists(packDir))
                {
                    App.Logger.WriteLine(LOG_IDENT, $"Enabled pack '{packId}' is missing, skipping");
                    continue;
                }

                foreach (string file in Directory.GetFiles(packDir, "*", SearchOption.AllDirectories))
                {
                    string relativePath = Path.GetRelativePath(packDir, file);

                    if (relativePath == InfoFile)
                        continue;

                    if (!IsAllowedFile(relativePath))
                    {
                        App.Logger.WriteLine(LOG_IDENT, $"[{packId}] Refusing {relativePath} (only images, sounds, fonts and meshes under content folders are allowed)");
                        continue;
                    }

                    string dest = Path.Combine(Paths.Modifications, relativePath);

                    if (File.Exists(dest) && !state.Applied.ContainsKey(relativePath))
                    {
                        App.Logger.WriteLine(LOG_IDENT, $"[{packId}] {relativePath} is already a manual mod, leaving it alone");
                        continue;
                    }

                    Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                    File.Copy(file, dest, true);
                    state.Applied[relativePath] = MD5Hash.FromFile(dest);
                }
            }

            App.Packs.Save();
            App.Logger.WriteLine(LOG_IDENT, $"{enabled.Count} pack(s) enabled, {state.Applied.Count} file(s) applied");
        }
    }
}
