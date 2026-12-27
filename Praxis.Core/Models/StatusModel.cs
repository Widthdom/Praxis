using CommunityToolkit.Mvvm.ComponentModel;

namespace Praxis.Core.Models;

public partial class StatusModel : ObservableObject
{
    [ObservableProperty]
    private LauncherStatusKind kind = LauncherStatusKind.Idle;

    [ObservableProperty]
    private string message = "Ready";

    [ObservableProperty]
    private bool isVisible;

    // Changes on every Set call, after the other properties, so a view can restart its display time even when the same status repeats.
    [ObservableProperty]
    private int revision;

    public void Set(LauncherStatusKind nextKind, string nextMessage)
    {
        Kind = nextKind;
        Message = string.IsNullOrWhiteSpace(nextMessage) ? "Ready" : nextMessage;
        IsVisible = nextKind != LauncherStatusKind.Idle || !string.Equals(Message, "Ready", StringComparison.Ordinal);
        Revision++;
    }

    public void Dismiss()
    {
        Kind = LauncherStatusKind.Idle;
        Message = "Ready";
        IsVisible = false;
    }
}
