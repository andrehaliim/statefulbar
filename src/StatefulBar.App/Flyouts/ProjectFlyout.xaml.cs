using System.Windows;
using System.Windows.Controls;
using StatefulBar.Core.Orchestration;
using StatefulBar.Core.Projects;

namespace StatefulBar.App.Flyouts;

internal sealed partial class ProjectFlyout : UserControl
{
    private readonly FlyoutList _list;

    public ProjectFlyout()
    {
        InitializeComponent();
        _list = new FlyoutList(List, Search);
        _list.Chosen += item =>
        {
            if (item.Value is string path)
            {
                ProjectChosen?.Invoke(path);
            }
        };
    }

    public event Action<string>? ProjectChosen;

    /// <summary>The pin of a row was clicked: pin the project on top, or unpin it.</summary>
    public event Action<string>? PinToggled;

    /// <summary>"Add project…": pick a folder and add it to <c>manualProjects</c>.</summary>
    public event Action? AddRequested;

    /// <summary>"Add root folder…": pick a folder, add it to <c>scanRoots</c> and scan it.</summary>
    public event Action? AddRootRequested;

    public IInputElement FocusTarget => _list.Focus;

    public void Reset() => _list.ClearSearch();

    /// <summary>Warning line at the top (why the flyout was opened for the user), or null to hide it.</summary>
    public void SetNotice(string? text)
    {
        Notice.Text = text ?? "";
        Notice.Visibility = text is null ? Visibility.Collapsed : Visibility.Visible;
    }

    public void SetBusy(bool busy) => Spinner.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;

    /// <summary>
    /// Pinned projects first (newest pin on top) under a "Pinned" header, then the rest by name under "All projects";
    /// without pins there are no headers.
    /// </summary>
    public void SetProjects(IReadOnlyList<ProjectInfo> projects, IReadOnlyList<string> pinnedPaths, string? current, bool scanning)
    {
        var (pinned, others) = ProjectPins.Split(projects, pinnedPaths);
        var items = new List<FlyoutItem>();
        if (pinned.Count > 0)
        {
            items.Add(FlyoutItem.Header(UiText.PinnedProjects));
            items.AddRange(pinned.Select(p => Item(p, current, isPinned: true)));
            if (others.Count > 0)
            {
                items.Add(FlyoutItem.Header(UiText.AllProjects));
            }
        }
        items.AddRange(others.Select(p => Item(p, current, isPinned: false)));
        _list.SetItems(items);
        Empty.Text = scanning ? "Scanning for projects…" : "No projects yet. Add a project or a root folder.";
        Empty.Visibility = projects.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private static FlyoutItem Item(ProjectInfo p, string? current, bool isPinned) => new()
    {
        Title = p.DisplayName,
        Detail = p.Available ? p.Path : p.Path + " (unavailable)",
        ToolTip = p.Path,
        IsEnabled = p.Available,
        IsCurrent = current is not null && string.Equals(p.Path, current, StringComparison.OrdinalIgnoreCase),
        Pinned = isPinned,
        Value = p.Path,
    };

    private void OnPinClick(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: FlyoutItem { Value: string path } })
        {
            PinToggled?.Invoke(path);
        }
        e.Handled = true;
    }

    private void OnAddClick(object sender, RoutedEventArgs e) => AddRequested?.Invoke();

    private void OnAddRootClick(object sender, RoutedEventArgs e) => AddRootRequested?.Invoke();
}
