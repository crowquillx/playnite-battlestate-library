using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Microsoft.Win32;
using Playnite.SDK;

namespace BattlestateLibrary
{
    /// <summary>Access to the launcher and to the state it leaves on this machine.</summary>
    public static class Launcher
    {
        private const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall";
        private const string LauncherKey = "{B0FDA062-7581-4D67-B085-C4E7C358037F}_is1";
        private const string ProcessName = "BsgLauncher";
        private static readonly ILogger logger = LogManager.GetLogger();

        public static string ExecutablePath
        {
            get
            {
                var dir = ReadUninstallEntries().FirstOrDefault(a => a.KeyName == LauncherKey)?.InstallLocation;
                var exe = string.IsNullOrEmpty(dir) ? null : Path.Combine(dir.Trim('"'), "BsgLauncher.exe");
                return exe != null && File.Exists(exe) ? exe : null;
            }
        }

        public static bool IsRunning
        {
            get
            {
                var processes = Process.GetProcessesByName(ProcessName);
                foreach (var process in processes)
                {
                    process.Dispose();
                }

                return processes.Length > 0;
            }
        }

        public static void Start()
        {
            var exe = ExecutablePath;
            if (exe == null)
            {
                throw new FileNotFoundException("Battlestate Games Launcher is not installed.");
            }

            Process.Start(new ProcessStartInfo(exe)
            {
                WorkingDirectory = Path.GetDirectoryName(exe),
                UseShellExecute = true
            })?.Dispose();
        }

        public static List<DetectedGame> FindGames(bool includeAll)
        {
            return GameScanner.Scan(ReadUninstallEntries(), ReadLauncherGames(), includeAll);
        }

        public static DetectedGame FindInstalled(string gameId)
        {
            return FindGames(false).FirstOrDefault(a => a.Id == gameId && a.IsInstalled);
        }

        private static List<string> ReadLauncherGames()
        {
            var path = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                @"Battlestate Games\BsgLauncher\settings");
            try
            {
                if (File.Exists(path))
                {
                    using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                    using (var reader = new StreamReader(stream))
                    {
                        return GameScanner.ParseLauncherGames(reader.ReadToEnd());
                    }
                }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                logger.Warn(e, "Could not read launcher settings.");
            }

            return new List<string>();
        }

        private static List<UninstallEntry> ReadUninstallEntries()
        {
            // Playnite is a 32-bit process, so both registry views are opened explicitly.
            var entries = new List<UninstallEntry>();
            foreach (var hive in new[] { RegistryHive.LocalMachine, RegistryHive.CurrentUser })
            {
                foreach (var view in new[] { RegistryView.Registry32, RegistryView.Registry64 })
                {
                    using (var root = RegistryKey.OpenBaseKey(hive, view))
                    using (var uninstall = root.OpenSubKey(UninstallKey))
                    {
                        foreach (var name in uninstall?.GetSubKeyNames() ?? new string[0])
                        {
                            if (name != LauncherKey && !name.StartsWith("EscapeFromTarkov", StringComparison.OrdinalIgnoreCase))
                            {
                                continue;
                            }

                            using (var key = uninstall.OpenSubKey(name))
                            {
                                entries.Add(new UninstallEntry
                                {
                                    KeyName = name,
                                    InstallLocation = key?.GetValue("InstallLocation") as string
                                });
                            }
                        }
                    }
                }
            }

            return entries;
        }
    }
}
