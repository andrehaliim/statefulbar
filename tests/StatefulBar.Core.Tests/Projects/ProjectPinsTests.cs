using StatefulBar.Core.Projects;
using StatefulBar.Core.Settings;

namespace StatefulBar.Core.Tests.Projects;

public sealed class ProjectPinsTests
{
    private static readonly string[] Known = [@"C:\Work\a", @"C:\Work\b", @"C:\Work\c", @"C:\Work\d"];

    private readonly AppSettings _settings = new();

    [Fact]
    public void Toggle_Pins_NewestFirst()
    {
        Assert.True(ProjectPins.Toggle(_settings, @"C:\Work\a", Known));
        Assert.True(ProjectPins.Toggle(_settings, @"C:\Work\b", Known));

        Assert.Equal([@"C:\Work\b", @"C:\Work\a"], _settings.PinnedProjects);
        Assert.True(ProjectPins.IsPinned(_settings, @"c:\work\A\"));
    }

    [Fact]
    public void Toggle_PinnedProject_Unpins()
    {
        ProjectPins.Toggle(_settings, @"C:\Work\a", Known);
        ProjectPins.Toggle(_settings, @"C:\Work\b", Known);

        Assert.False(ProjectPins.Toggle(_settings, @"c:\work\a", Known));

        Assert.Equal([@"C:\Work\b"], _settings.PinnedProjects);
    }

    [Fact]
    public void Toggle_FourthPin_DropsTheOldest()
    {
        foreach (var p in Known)
        {
            ProjectPins.Toggle(_settings, p, Known);
        }

        Assert.Equal([@"C:\Work\d", @"C:\Work\c", @"C:\Work\b"], _settings.PinnedProjects);
    }

    [Fact]
    public void Toggle_DropsPinsNoLongerInTheCatalog_BeforeTheOldestVisible()
    {
        _settings.PinnedProjects = [@"C:\Work\b", @"C:\Gone\x", @"C:\Work\a"];

        ProjectPins.Toggle(_settings, @"C:\Work\c", Known);

        Assert.Equal([@"C:\Work\c", @"C:\Work\b", @"C:\Work\a"], _settings.PinnedProjects);
    }

    [Fact]
    public void Unpin_NotPinned_ReturnsFalse()
    {
        Assert.False(ProjectPins.Unpin(_settings, @"C:\Work\a"));
    }

    [Fact]
    public void Split_PinnedInPinOrder_RestByCatalogOrder_MissingPinsSkipped()
    {
        IReadOnlyList<ProjectInfo> catalog =
        [
            new(@"C:\Work\a", "a", true, null),
            new(@"C:\Work\b", "b", true, null),
            new(@"C:\Work\c", "c", false, null),
            new(@"C:\Work\d", "d", true, null),
        ];

        var (pinned, others) = ProjectPins.Split(catalog, [@"C:\Work\c", @"C:\Gone\x", @"c:\work\a"]);

        Assert.Equal(["c", "a"], pinned.Select(p => p.DisplayName));
        Assert.Equal(["b", "d"], others.Select(p => p.DisplayName));
    }

    [Fact]
    public void Settings_HandEditedPins_NormalizedDeduplicatedAndCut()
    {
        _settings.PinnedProjects = [@"C:\Work\a\", "", "relative", @"c:\work\A", @"C:\Work\b", @"C:\Work\c", @"C:\Work\d"];

        Assert.Equal([@"C:\Work\a", @"C:\Work\b", @"C:\Work\c"], _settings.PinnedProjects);
    }
}
