using LP.UI.Infrastructure;

namespace LP.UI.ViewModels;

public abstract class PageViewModel : ObservableObject
{
    public abstract string Title { get; }

    public abstract string Subtitle { get; }

    // Path markup in a 16×16 box, drawn with a stroke in the sidebar.
    public abstract string IconData { get; }

    // Sidebar section the page belongs to: pages are grouped by it, and a non-empty section gets a separator and a caption,
    // shown as written (in capitals, as in the design).
    public virtual string Section => "";

    public abstract void Refresh();
}
