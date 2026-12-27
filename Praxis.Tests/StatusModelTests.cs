using Praxis.Core.Models;

namespace Praxis.Tests;

public class StatusModelTests
{
    [Fact]
    public void Set_RaisesRevisionLast_EvenWhenTheSameStatusRepeats()
    {
        var status = new StatusModel();
        status.Set(LauncherStatusKind.Error, "Command not found: x");
        var changes = new List<string?>();
        status.PropertyChanged += (_, e) => changes.Add(e.PropertyName);

        status.Set(LauncherStatusKind.Error, "Command not found: x");
        Assert.Equal([nameof(StatusModel.Revision)], changes);

        changes.Clear();
        status.Set(LauncherStatusKind.Success, "Saved.");
        Assert.Equal(nameof(StatusModel.Revision), changes[^1]);
        Assert.Single(changes, nameof(StatusModel.Revision));
    }

    [Fact]
    public void Dismiss_DoesNotRaiseRevision()
    {
        var status = new StatusModel();
        status.Set(LauncherStatusKind.Error, "Command not found: x");
        var changes = new List<string?>();
        status.PropertyChanged += (_, e) => changes.Add(e.PropertyName);

        status.Dismiss();

        Assert.False(status.IsVisible);
        Assert.DoesNotContain(nameof(StatusModel.Revision), changes);
    }
}
