using System.ComponentModel;

namespace Daisy.Tests;

public class ModItemTests
{
    [Fact]
    public void SourceBadge_WhenSourceEmpty_ReturnsUnknown()
    {
        var mod = new ModItem { Source = "" };
        Assert.Equal("Unknown", mod.SourceBadge);
    }

    [Fact]
    public void SourceBadge_WhenSourceWhitespace_ReturnsUnknown()
    {
        var mod = new ModItem { Source = "   " };
        Assert.Equal("Unknown", mod.SourceBadge);
    }

    [Fact]
    public void SourceBadge_WhenSourceSet_ReturnsSource()
    {
        var mod = new ModItem { Source = "Steam Workshop link" };
        Assert.Equal("Steam Workshop link", mod.SourceBadge);
    }

    [Theory]
    [InlineData(true, "Selected")]
    [InlineData(false, "Available")]
    public void SelectedText_ReturnsCorrect(bool selected, string expected)
    {
        var mod = new ModItem { IsSelected = selected };
        Assert.Equal(expected, mod.SelectedText);
    }

    [Fact]
    public void PropertyChanged_FiresForIsSelected()
    {
        var mod = new ModItem();
        var events = new List<string>();
        mod.PropertyChanged += (_, e) => events.Add(e.PropertyName!);

        mod.IsSelected = true;

        Assert.Contains("IsSelected", events);
        Assert.Contains("SelectedText", events);
    }

    [Fact]
    public void PropertyChanged_DoesNotFire_WhenSameValue()
    {
        var mod = new ModItem { IsSelected = true };
        var fired = false;
        mod.PropertyChanged += (_, _) => fired = true;

        mod.IsSelected = true;

        Assert.False(fired);
    }

    [Fact]
    public void DefaultValues_AreCorrect()
    {
        var mod = new ModItem();
        Assert.Equal(string.Empty, mod.Name);
        Assert.Equal(string.Empty, mod.Source);
        Assert.Equal(string.Empty, mod.Path);
        Assert.False(mod.IsSelected);
    }
}
