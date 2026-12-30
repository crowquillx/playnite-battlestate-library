using System;
using System.IO;
using System.Linq;
using BattlestateLibrary;
using Xunit;

public class GameScannerTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "bsg-tests-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(root))
        {
            Directory.Delete(root, true);
        }
    }

    private string Folder(string name, params string[] files)
    {
        var dir = Path.Combine(root, name);
        Directory.CreateDirectory(dir);
        foreach (var file in files)
        {
            File.WriteAllText(Path.Combine(dir, file), string.Empty);
        }

        return dir;
    }

    private static UninstallEntry Entry(string key, string dir) =>
        new UninstallEntry { KeyName = key, InstallLocation = dir };

    [Fact]
    public void UnfinishedDownloadIsListedButNotInstalled()
    {
        var dir = Folder("tarkov", "eft_live_1.4.0.bsgp.mcd");
        var game = Assert.Single(GameScanner.Scan(new[] { Entry("EscapeFromTarkov", dir) }, new string[0], false));
        Assert.Equal("eft", game.Id);
        Assert.False(game.IsInstalled);
        Assert.Null(game.InstallDirectory);
    }

    [Fact]
    public void InstalledGamesAreFoundWithQuotesAndTrailingSlash()
    {
        var eft = Folder("eft", GameScanner.EftExe);
        var arena = Folder("arena", GameScanner.ArenaExe);
        var games = GameScanner.Scan(new[]
        {
            Entry("EscapeFromTarkov", "\"" + eft + "\\\""),
            Entry("EscapeFromTarkovArena", arena)
        }, new string[0], false);
        Assert.Equal(new[] { "arena", "eft" }, games.Select(a => a.Id));
        Assert.All(games, a => Assert.True(a.IsInstalled));
        Assert.Equal(eft, games[1].InstallDirectory);
    }

    [Fact]
    public void OtherBranchIsSeparateFromLive()
    {
        var games = GameScanner.Scan(new[]
        {
            Entry("EscapeFromTarkov", Folder("live", GameScanner.EftExe)),
            Entry("EscapeFromTarkov_ETS", Folder("ets", GameScanner.EftExe))
        }, new string[0], false);
        Assert.Equal(new[] { "eft", "eft-ets" }, games.Select(a => a.Id));
        Assert.Equal("Escape from Tarkov (ETS)", games[1].Name);
    }

    [Fact]
    public void InstalledCopyWinsOverStaleDuplicate()
    {
        var games = GameScanner.Scan(new[]
        {
            Entry("EscapeFromTarkov", Path.Combine(root, "missing")),
            Entry("EscapeFromTarkov", Folder("eft", GameScanner.EftExe))
        }, new string[0], false);
        Assert.True(Assert.Single(games).IsInstalled);
    }

    [Fact]
    public void SteamUnrelatedAndEmptyEntriesAreIgnored()
    {
        var games = GameScanner.Scan(new[]
        {
            Entry("EscapeFromTarkov", Folder(@"steamapps\common\eft", GameScanner.EftExe)),
            Entry("SomethingElse", Folder("other", GameScanner.EftExe)),
            Entry("EscapeFromTarkov", null)
        }, new string[0], false);
        Assert.Empty(games);
    }

    [Fact]
    public void LauncherOnlyGamesNeedTheOption()
    {
        var known = new[] { "eft", "arena" };
        Assert.Empty(GameScanner.Scan(new UninstallEntry[0], known, false));
        Assert.Equal(2, GameScanner.Scan(new UninstallEntry[0], known, true).Count);
    }

    [Fact]
    public void ParsesGameNamesAndToleratesBadInput()
    {
        var json = "{\"games\":[{\"branches\":[{\"name\":\"live\"}],\"name\":\"eft\"},{\"name\": \"arena\"}],\"at\":\"x\"}";
        Assert.Equal(new[] { "eft", "arena" }, GameScanner.ParseLauncherGames(json));
        Assert.Empty(GameScanner.ParseLauncherGames("not json"));
        Assert.Empty(GameScanner.ParseLauncherGames(null));
    }
}
