using AVAFlight.Avalonia.Desktop;

namespace AVAFlight.Tests.UI;

/// <summary>The Linux desktop entry that <c>AVAFlight install-desktop</c> writes.</summary>
public class DesktopEntryTests
{
    [Fact]
    public void TheEntry_RunsTheGame_WithItsIcon_AndMatchesItsWindow()
    {
        var text = DesktopEntry.Text("/opt/avaflight/AVAFlight", "/home/me/.local/share/icons/hicolor/512x512/apps/avaflight.png");
        var lines = text.Split('\n');
        Assert.Equal("[Desktop Entry]", lines[0]);
        Assert.Contains("Type=Application", lines);
        Assert.Contains("Name=AVAFlight", lines);
        Assert.Contains("Exec=\"/opt/avaflight/AVAFlight\"", lines);
        Assert.Contains("TryExec=/opt/avaflight/AVAFlight", lines);
        Assert.Contains("Icon=/home/me/.local/share/icons/hicolor/512x512/apps/avaflight.png", lines);
        Assert.Contains("StartupWMClass=AVAFlight", lines);
        Assert.Contains(lines, l => l.StartsWith("Categories=") && l.Contains("Game;") && l.EndsWith(';'));
        Assert.DoesNotContain('\r', text);
    }

    [Theory]
    [InlineData("/opt/My Games/game", "\"/opt/My Games/game\"")]
    [InlineData("/opt/a\"b/game", "\"/opt/a\\\\\"b/game\"")]          // " escaped, and that backslash once more
    [InlineData("/opt/$HOME/game", "\"/opt/\\\\$HOME/game\"")]
    [InlineData("/opt/100%/game", "\"/opt/100%%/game\"")]             // % starts a field code
    public void Exec_QuotesThePath_AsTheSpecSays(string path, string expected) =>
        Assert.Equal(expected, DesktopEntry.Quote(path));

    [Fact]
    public void Install_WritesTheEntryAndIcon_AndUninstallTakesThemAway()
    {
        var home = Directory.CreateTempSubdirectory();
        try
        {
            var written = DesktopEntry.Install(home.FullName, "/opt/avaflight/AVAFlight", [1, 2, 3]);
            Assert.Equal([Path.Combine(home.FullName, "applications", "avaflight.desktop"),
                          Path.Combine(home.FullName, "icons", "hicolor", "512x512", "apps", "avaflight.png")], written);
            Assert.Equal([1, 2, 3], File.ReadAllBytes(written[1]));
            Assert.Contains("Icon=" + written[1], File.ReadAllText(written[0]));

            DesktopEntry.Install(home.FullName, "/elsewhere/AVAFlight", [4]);   // again, after moving: replaced
            Assert.Contains("TryExec=/elsewhere/AVAFlight", File.ReadAllText(written[0]));

            Assert.Equal(written, DesktopEntry.Uninstall(home.FullName));
            Assert.False(File.Exists(written[0]));
            Assert.Empty(DesktopEntry.Uninstall(home.FullName));
        }
        finally { home.Delete(recursive: true); }
    }

    [Fact]
    public void TheDataFolder_IsXdgDataHome_ElseLocalShare()
    {
        Assert.Equal("/data", DesktopEntry.DataHome("/data", "/home/me"));
        Assert.Equal(Path.Combine("/home/me", ".local", "share"), DesktopEntry.DataHome(null, "/home/me"));
        Assert.Equal(Path.Combine("/home/me", ".local", "share"), DesktopEntry.DataHome("relative/path", "/home/me")); // the spec ignores those
    }

    [Fact]
    public void TheCommands_AreRecognised_AndNothingElse()
    {
        Assert.True(DesktopEntry.IsCommand(["install-desktop"]));
        Assert.True(DesktopEntry.IsCommand(["Uninstall-Desktop"]));
        Assert.False(DesktopEntry.IsCommand(["--fighter"]));
        Assert.False(DesktopEntry.IsCommand([]));
    }
}
