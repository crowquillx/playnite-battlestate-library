using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace BattlestateLibrary
{
    /// <summary>An uninstall registry entry: subkey name and InstallLocation value.</summary>
    public class UninstallEntry
    {
        public string KeyName { get; set; }
        public string InstallLocation { get; set; }
    }

    public class DetectedGame
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string InstallDirectory { get; set; }
        public string Executable { get; set; }
        public bool IsInstalled => Executable != null;
    }

    /// <summary>Works out which games exist from registry entries and launcher settings.</summary>
    public static class GameScanner
    {
        public const string EftId = "eft";
        public const string ArenaId = "arena";
        public const string EftExe = "EscapeFromTarkov.exe";
        public const string ArenaExe = "EscapeFromTarkovArena.exe";
        private const string KeyPrefix = "EscapeFromTarkov";

        public static string ExecutableName(string gameId)
        {
            return gameId == ArenaId ? ArenaExe : EftExe;
        }

        /// <param name="launcherGames">Game names known to the launcher ("eft", "arena").</param>
        /// <param name="includeAll">Also return launcher games with no trace of an install.</param>
        public static List<DetectedGame> Scan(
            IEnumerable<UninstallEntry> entries, IEnumerable<string> launcherGames, bool includeAll)
        {
            var games = new Dictionary<string, DetectedGame>(StringComparer.OrdinalIgnoreCase);
            foreach (var entry in entries)
            {
                var dir = CleanPath(entry.InstallLocation);
                if (dir == null || !entry.KeyName.StartsWith(KeyPrefix, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                // Copies owned by Steam belong to the Steam library plugin.
                if (dir.IndexOf(@"\steamapps\", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    continue;
                }

                var game = Create(IdFor(entry.KeyName, dir));

                // The launcher writes this key when a download starts, so the key alone
                // does not mean the game is installed. The executable does.
                var exe = Path.Combine(dir, ExecutableName(game.Id));
                if (File.Exists(exe))
                {
                    game.InstallDirectory = dir;
                    game.Executable = exe;
                }

                if (!games.TryGetValue(game.Id, out var known) || (!known.IsInstalled && game.IsInstalled))
                {
                    games[game.Id] = game;
                }
            }

            if (includeAll)
            {
                foreach (var id in launcherGames.Where(a => a == EftId || a == ArenaId))
                {
                    if (!games.ContainsKey(id))
                    {
                        games[id] = Create(id);
                    }
                }
            }

            return games.Values.OrderBy(a => a.Id, StringComparer.Ordinal).ToList();
        }

        /// <summary>
        /// Reads only the game names. The settings file also holds login tokens, so it is
        /// never deserialized as a whole, logged or kept.
        /// </summary>
        public static List<string> ParseLauncherGames(string settingsJson)
        {
            return Regex.Matches(settingsJson ?? string.Empty, "\"name\"\\s*:\\s*\"(eft|arena)\"")
                .Cast<Match>().Select(a => a.Groups[1].Value).Distinct().ToList();
        }

        private static string IdFor(string keyName, string dir)
        {
            var suffix = keyName.Substring(KeyPrefix.Length).Trim(' ', '_', '-').ToLowerInvariant();
            if (suffix.Contains("arena") || File.Exists(Path.Combine(dir, ArenaExe)))
            {
                return ArenaId;
            }

            // Other branches, such as the test server, install beside the live game.
            return suffix.Length == 0 ? EftId : EftId + "-" + suffix;
        }

        private static DetectedGame Create(string id)
        {
            var name = "Escape from Tarkov";
            if (id == ArenaId)
            {
                name = "Escape from Tarkov: Arena";
            }
            else if (id != EftId)
            {
                name += " (" + id.Substring(EftId.Length + 1).ToUpperInvariant() + ")";
            }

            return new DetectedGame { Id = id, Name = name };
        }

        private static string CleanPath(string path)
        {
            path = path?.Trim().Trim('"');
            if (string.IsNullOrEmpty(path) || path.IndexOfAny(Path.GetInvalidPathChars()) >= 0)
            {
                return null;
            }

            return path.TrimEnd('\\', '/');
        }
    }
}
