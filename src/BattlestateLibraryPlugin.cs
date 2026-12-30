using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Controls;
using Playnite.SDK;
using Playnite.SDK.Models;
using Playnite.SDK.Plugins;

namespace BattlestateLibrary
{
    public class BattlestateLibraryPlugin : LibraryPlugin
    {
        private static readonly ILogger logger = LogManager.GetLogger();
        private readonly BattlestateSettings settings;

        public override Guid Id { get; } = Guid.Parse("7e0f2c1a-94b3-4a57-8d2e-3f6a51c8b9d4");
        public override string Name => "Battlestate Games";
        public override string LibraryIcon { get; } =
            Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), "icon.png");
        public override LibraryClient Client { get; } = new BattlestateClient();

        public BattlestateLibraryPlugin(IPlayniteAPI api) : base(api)
        {
            settings = new BattlestateSettings(this);
            Properties = new LibraryPluginProperties { HasSettings = true };
        }

        public override IEnumerable<GameMetadata> GetGames(LibraryGetGamesArgs args)
        {
            var games = Launcher.FindGames(settings.IncludeAll);
            logger.Info($"Found {games.Count} Battlestate game(s), {games.Count(a => a.IsInstalled)} installed.");
            return games.Select(a => new GameMetadata
            {
                GameId = a.Id,
                Name = a.Name,
                IsInstalled = a.IsInstalled,
                InstallDirectory = a.InstallDirectory,
                Icon = a.IsInstalled ? new MetadataFile(a.Executable) : null,
                Source = new MetadataNameProperty(Name),
                Platforms = new HashSet<MetadataProperty> { new MetadataSpecProperty("pc_windows") }
            }).ToList();
        }

        public override IEnumerable<PlayController> GetPlayActions(GetPlayActionsArgs args)
        {
            if (args.Game.PluginId == Id)
            {
                yield return new BattlestatePlayController(args.Game);
            }
        }

        public override IEnumerable<InstallController> GetInstallActions(GetInstallActionsArgs args)
        {
            if (args.Game.PluginId == Id)
            {
                yield return new BattlestateInstallController(args.Game);
            }
        }

        public override IEnumerable<UninstallController> GetUninstallActions(GetUninstallActionsArgs args)
        {
            if (args.Game.PluginId == Id)
            {
                yield return new BattlestateUninstallController(args.Game);
            }
        }

        public override ISettings GetSettings(bool firstRunSettings) => settings;

        public override UserControl GetSettingsView(bool firstRunView) => new BattlestateSettingsView();
    }

    public class BattlestateClient : LibraryClient
    {
        public override bool IsInstalled => Launcher.ExecutablePath != null;
        public override string Icon => Launcher.ExecutablePath;

        public override void Open() => Launcher.Start();
    }
}
