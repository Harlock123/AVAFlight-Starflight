namespace AVAFlight.Tests.UI;

/// <summary>The icon the program carries: the PNG install-desktop writes out, and the version it prints.</summary>
public class AppIconTests
{
    [Fact]
    public void The_app_carries_its_icon_as_a_png()
    {
        using var png = typeof(AVAFlight.Avalonia.Program).Assembly.GetManifestResourceStream("AppIcon.png");
        Assert.NotNull(png);
        var header = new byte[8];
        png.ReadExactly(header);
        Assert.Equal(new byte[] { 0x89, (byte)'P', (byte)'N', (byte)'G', 0x0D, 0x0A, 0x1A, 0x0A }, header);
    }

    [Fact]
    public void The_version_is_the_projects()
    {
        Assert.Matches(@"^\d+\.\d+\.\d+$", AVAFlight.Avalonia.Program.Version);
        Assert.NotEqual("1.1.0", AVAFlight.Avalonia.Program.Version);
    }
}
