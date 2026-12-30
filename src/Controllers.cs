using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Playnite.SDK;
using Playnite.SDK.Models;
using Playnite.SDK.Plugins;

namespace BattlestateLibrary
{
    internal static class Poll
    {
        private static readonly ILogger logger = LogManager.GetLogger();

        public static void Run(Func<CancellationToken, Task> work, CancellationToken token)
        {
            Task.Run(async () =>
            {
                try
                {
                    await work(token);
                }
                catch (OperationCanceledException)
                {
                }
                catch (Exception e)
                {
                    logger.Error(e, "Battlestate Games monitoring failed.");
                }
            });
        }
    }

    /// <summary>
    /// The game only starts from the launcher, so this opens the launcher, waits for the
    /// player to press Play, then times the game process rather than the launcher.
    /// </summary>
    public class BattlestatePlayController : PlayController
    {
        private static readonly TimeSpan launcherClosedGrace = TimeSpan.FromSeconds(60);
        private readonly CancellationTokenSource cancel = new CancellationTokenSource();

        public BattlestatePlayController(Game game) : base(game)
        {
            Name = "Battlestate Games Launcher";
        }

        public override void Play(PlayActionArgs args)
        {
            var processName = Path.GetFileNameWithoutExtension(GameScanner.ExecutableName(Game.GameId));
            Launcher.Start();
            Poll.Run(token => Watch(processName, token), cancel.Token);
        }

        private async Task Watch(string processName, CancellationToken token)
        {
            var launcherSeen = DateTime.UtcNow;
            int? processId;
            while ((processId = FindProcess(processName)) == null)
            {
                if (Launcher.IsRunning)
                {
                    launcherSeen = DateTime.UtcNow;
                }
                else if (DateTime.UtcNow - launcherSeen > launcherClosedGrace)
                {
                    // Launcher was closed without starting the game.
                    InvokeOnStopped(new GameStoppedEventArgs(0));
                    return;
                }

                await Task.Delay(2000, token);
            }

            var watch = Stopwatch.StartNew();
            InvokeOnStarted(new GameStartedEventArgs { StartedProcessId = processId.Value });
            while (FindProcess(processName) != null)
            {
                await Task.Delay(2000, token);
            }

            InvokeOnStopped(new GameStoppedEventArgs((ulong)watch.Elapsed.TotalSeconds));
        }

        // Matched by name only: BattlEye blocks reading the module path of the game process.
        private static int? FindProcess(string name)
        {
            var processes = Process.GetProcessesByName(name);
            var id = processes.FirstOrDefault()?.Id;
            foreach (var process in processes)
            {
                process.Dispose();
            }

            return id;
        }

        public override void Dispose()
        {
            cancel.Cancel();
        }
    }

    public class BattlestateInstallController : InstallController
    {
        private readonly CancellationTokenSource cancel = new CancellationTokenSource();

        public BattlestateInstallController(Game game) : base(game)
        {
            Name = "Install with Battlestate Games Launcher";
        }

        public override void Install(InstallActionArgs args)
        {
            Launcher.Start();
            Poll.Run(async token =>
            {
                DetectedGame found;
                while ((found = Launcher.FindInstalled(Game.GameId)) == null)
                {
                    await Task.Delay(10000, token);
                }

                InvokeOnInstalled(new GameInstalledEventArgs(
                    new GameInstallationData { InstallDirectory = found.InstallDirectory }));
            }, cancel.Token);
        }

        public override void Dispose()
        {
            cancel.Cancel();
        }
    }

    public class BattlestateUninstallController : UninstallController
    {
        private readonly CancellationTokenSource cancel = new CancellationTokenSource();

        public BattlestateUninstallController(Game game) : base(game)
        {
            Name = "Uninstall with Battlestate Games Launcher";
        }

        public override void Uninstall(UninstallActionArgs args)
        {
            Launcher.Start();
            Poll.Run(async token =>
            {
                while (Launcher.FindInstalled(Game.GameId) != null)
                {
                    await Task.Delay(5000, token);
                }

                InvokeOnUninstalled(new GameUninstalledEventArgs());
            }, cancel.Token);
        }

        public override void Dispose()
        {
            cancel.Cancel();
        }
    }
}
