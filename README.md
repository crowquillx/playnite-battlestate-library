# Battlestate Games library for Playnite

Playnite library plugin that imports Escape from Tarkov and Escape from Tarkov: Arena
from the Battlestate Games Launcher.

- Finds games through the launcher's uninstall registry entries. A game still downloading
  is imported as not installed.
- **Play** opens the launcher. Press Play there; playtime counts the game, not the launcher.
- **Install** and **Uninstall** open the launcher and update Playnite when it is done.
- Copies installed through Steam are left to Playnite's Steam plugin.

By default only games with a trace on this PC are imported. A setting also imports the
launcher's other games, which can include ones you do not own.

The launcher's settings file contains login tokens. The plugin only extracts game names
from it, and never logs, stores or sends its contents. It makes no network requests.

## Build

Needs the .NET 8 SDK and Windows.

    dotnet test tests
    dotnet build src -c Release

The plugin is written to `src/bin/Release`. Pack it with Playnite's `Toolbox.exe`:

    Toolbox.exe pack src\bin\Release dist

Not affiliated with Battlestate Games.
