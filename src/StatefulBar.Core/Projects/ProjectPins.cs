using StatefulBar.Core.Settings;

namespace StatefulBar.Core.Projects;

/// <summary>
/// Pinned projects (<c>pinnedProjects</c>): at most <see cref="Max"/>, newest pin first. Pinning a fourth drops the oldest.
/// The project flyout shows the pins on top in that order and every other project below, by name.
/// </summary>
public static class ProjectPins
{
    public const int Max = 3;

    public static bool IsPinned(AppSettings settings, string path)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var key = PathKey.Normalize(path);
        return settings.PinnedProjects.Any(p => string.Equals(p, key, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Pins <paramref name="path"/> on top, or unpins it when it is pinned. Pins that are no longer in
    /// <paramref name="known"/> (the current catalog: hidden, removed, or gone from every scan root) are dropped first, so
    /// they never push out a visible pin. Returns true when the project is pinned afterwards.
    /// </summary>
    public static bool Toggle(AppSettings settings, string path, IEnumerable<string> known)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(known);
        var key = PathKey.Normalize(path);
        if (Unpin(settings, key))
        {
            return false;
        }
        var present = new HashSet<string>(known.Select(PathKey.Normalize), StringComparer.OrdinalIgnoreCase);
        var kept = settings.PinnedProjects.Where(present.Contains).Take(Max - 1);
        settings.PinnedProjects = [key, .. kept];
        return true;
    }

    /// <summary>Removes <paramref name="path"/> from the pins; true when it was pinned.</summary>
    public static bool Unpin(AppSettings settings, string path)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var key = PathKey.Normalize(path);
        return settings.PinnedProjects.RemoveAll(p => string.Equals(p, key, StringComparison.OrdinalIgnoreCase)) > 0;
    }

    /// <summary>
    /// The catalog split for the flyout: pinned projects in pin order (newest first), then the rest in catalog order
    /// (by name). Pins missing from the catalog are skipped.
    /// </summary>
    public static (IReadOnlyList<ProjectInfo> Pinned, IReadOnlyList<ProjectInfo> Others) Split(
        IReadOnlyList<ProjectInfo> catalog, IReadOnlyList<string> pinned)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(pinned);
        var byPath = new Dictionary<string, ProjectInfo>(StringComparer.OrdinalIgnoreCase);
        foreach (var project in catalog)
        {
            byPath.TryAdd(project.Path, project);
        }
        var top = new List<ProjectInfo>();
        foreach (var path in pinned)
        {
            if (byPath.Remove(path, out var project))
            {
                top.Add(project);
            }
        }
        return (top, [.. catalog.Where(p => byPath.ContainsKey(p.Path))]);
    }
}
