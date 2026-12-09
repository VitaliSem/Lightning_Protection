using LP.UI.Infrastructure;

namespace LP.UI.ViewModels;

public abstract class PageViewModel : ObservableObject
{
    public abstract string Title { get; }

    public abstract string Subtitle { get; }

    // Path markup in a 16×16 box, drawn with a stroke in the sidebar.
    public abstract string IconData { get; }

    // Optional part of the icon drawn with a dashed stroke over IconData (same box).
    public virtual string? IconDashedData => null;

    // Sidebar section the page belongs to (a key, never shown): pages are grouped by it, and a non-empty section gets a
    // separator and the caption of its first page.
    public virtual string Section => "";

    // Caption of the section, shown as written (in capitals, as in the design).
    public virtual string SectionCaption => "";

    // False for a section that gets only the separator, without the caption.
    public virtual bool HasSectionCaption => true;

    public abstract void Refresh();

    public event EventHandler? DrawingChanged;

    protected void OnDrawingChanged() => DrawingChanged?.Invoke(this, EventArgs.Empty);
}
