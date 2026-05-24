using System.ComponentModel;

namespace Daisy.Tests;

public class ServerItemTests
{
    [Fact]
    public void PlayerText_WhenMaxPlayersZero_ReturnsDash()
    {
        var server = new ServerItem { Players = 5, MaxPlayers = 0 };
        Assert.Equal("-", server.PlayerText);
    }

    [Fact]
    public void PlayerText_WhenMaxPlayersSet_ReturnsFormat()
    {
        var server = new ServerItem { Players = 12, MaxPlayers = 60 };
        Assert.Equal("12/60", server.PlayerText);
    }

    [Fact]
    public void PingText_WhenZero_ReturnsDash()
    {
        var server = new ServerItem { PingMs = 0 };
        Assert.Equal("-", server.PingText);
    }

    [Fact]
    public void PingText_WhenPositive_ReturnsMs()
    {
        var server = new ServerItem { PingMs = 45 };
        Assert.Equal("45 ms", server.PingText);
    }

    [Theory]
    [InlineData(true, "Yes")]
    [InlineData(false, "No")]
    public void PasswordText_ReturnsCorrect(bool requires, string expected)
    {
        var server = new ServerItem { RequiresPassword = requires };
        Assert.Equal(expected, server.PasswordText);
    }

    [Theory]
    [InlineData(true, "1PP")]
    [InlineData(false, "3PP")]
    public void PerspectiveText_ReturnsCorrect(bool firstPerson, string expected)
    {
        var server = new ServerItem { FirstPersonOnly = firstPerson };
        Assert.Equal(expected, server.PerspectiveText);
    }

    [Theory]
    [InlineData(true, false, "PvP")]
    [InlineData(false, true, "PvE")]
    [InlineData(true, true, "PvPvE")]
    [InlineData(false, false, "Mode unknown")]
    public void PlayStyleText_ReturnsCorrect(bool pvp, bool pve, string expected)
    {
        var server = new ServerItem { IsPvp = pvp, IsPve = pve };
        Assert.Equal(expected, server.PlayStyleText);
    }

    [Fact]
    public void AvailabilityText_WhenFull_ReturnsFull()
    {
        var server = new ServerItem { Players = 60, MaxPlayers = 60 };
        Assert.Equal("Full", server.AvailabilityText);
    }

    [Fact]
    public void AvailabilityText_WhenLocked_ReturnsLocked()
    {
        var server = new ServerItem { RequiresPassword = true, Players = 10, MaxPlayers = 60 };
        Assert.Equal("Locked", server.AvailabilityText);
    }

    [Fact]
    public void AvailabilityText_WhenOpenNoStatus_ReturnsOpen()
    {
        var server = new ServerItem { Players = 10, MaxPlayers = 60 };
        Assert.Equal("Open", server.AvailabilityText);
    }

    [Fact]
    public void AvailabilityText_WhenHasStatus_ReturnsStatus()
    {
        var server = new ServerItem { Players = 10, MaxPlayers = 60, Status = "DZSA index" };
        Assert.Equal("DZSA index", server.AvailabilityText);
    }

    [Fact]
    public void FavoriteGlyph_WhenFavorite_ReturnsStar()
    {
        var server = new ServerItem { IsFavorite = true };
        Assert.Equal("★", server.FavoriteGlyph);
    }

    [Fact]
    public void FavoriteGlyph_WhenNotFavorite_ReturnsEmptyStar()
    {
        var server = new ServerItem { IsFavorite = false };
        Assert.Equal("☆", server.FavoriteGlyph);
    }

    [Fact]
    public void EndpointText_CombinesAddressAndGamePort()
    {
        var server = new ServerItem { Address = "192.168.1.1", GamePort = 2302 };
        Assert.Equal("192.168.1.1:2302", server.EndpointText);
    }

    [Fact]
    public void QueryEndpointText_CombinesAddressAndQueryPort()
    {
        var server = new ServerItem { Address = "10.0.0.1", QueryPort = 27016 };
        Assert.Equal("10.0.0.1:27016", server.QueryEndpointText);
    }

    [Fact]
    public void LastSeenText_WhenDefault_ReturnsNotQueried()
    {
        var server = new ServerItem { LastSeen = default };
        Assert.Equal("Not queried", server.LastSeenText);
    }

    [Fact]
    public void LastSeenText_WhenSet_ReturnsFormattedDate()
    {
        var server = new ServerItem { LastSeen = new DateTime(2025, 6, 15, 14, 30, 0) };
        Assert.NotEqual("Not queried", server.LastSeenText);
    }

    [Fact]
    public void VersionText_WhenEmpty_ReturnsUnknown()
    {
        var server = new ServerItem { Version = "" };
        Assert.Equal("Version unknown", server.VersionText);
    }

    [Fact]
    public void VersionText_WhenSet_ReturnsVersion()
    {
        var server = new ServerItem { Version = "2.18" };
        Assert.Equal("2.18", server.VersionText);
    }

    [Fact]
    public void PropertyChanged_FiresForName()
    {
        var server = new ServerItem();
        var events = new List<string>();
        server.PropertyChanged += (_, e) => events.Add(e.PropertyName!);

        server.Name = "Test Server";

        Assert.Contains("Name", events);
    }

    [Fact]
    public void PropertyChanged_FiresForDerivedProperties_WhenPlayersChange()
    {
        var server = new ServerItem();
        var events = new List<string>();
        server.PropertyChanged += (_, e) => events.Add(e.PropertyName!);

        server.Players = 10;

        Assert.Contains("Players", events);
        Assert.Contains("PlayerText", events);
        Assert.Contains("AvailabilityText", events);
    }

    [Fact]
    public void PropertyChanged_DoesNotFire_WhenSameValue()
    {
        var server = new ServerItem { Players = 10 };
        var fired = false;
        server.PropertyChanged += (_, _) => fired = true;

        server.Players = 10;

        Assert.False(fired);
    }

    [Fact]
    public void DefaultValues_AreCorrect()
    {
        var server = new ServerItem();
        Assert.Equal(string.Empty, server.Name);
        Assert.Equal(string.Empty, server.Address);
        Assert.Equal(2302, server.GamePort);
        Assert.Equal(27016, server.QueryPort);
        Assert.Equal(0, server.Players);
        Assert.False(server.IsFavorite);
    }
}
