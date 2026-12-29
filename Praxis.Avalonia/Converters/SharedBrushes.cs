using System.Collections.Concurrent;
using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace Praxis.Avalonia.Converters;

/// <summary>
/// Reuses one immutable brush per color. A new brush for an unchanged color would count as a
/// property change and restart the background transition of every button.
/// </summary>
internal static class SharedBrushes
{
    private static readonly ConcurrentDictionary<string, IBrush> Brushes = new(StringComparer.Ordinal);

    public static IBrush Get(string color)
        => Brushes.GetOrAdd(color, static value => new ImmutableSolidColorBrush(Color.Parse(value)));
}
