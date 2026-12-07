namespace Blackglass.Clip.Core;

/// <summary>
/// The most recent copies, newest first. Copying something that is already in the list moves it
/// to the top instead of adding it twice.
/// </summary>
public sealed class ClipHistory
{
    public const int MinCapacity = 1;
    public const int MaxCapacity = 50;
    public const int DefaultCapacity = 10;

    private readonly List<ClipEntry> _entries = [];
    private int _capacity;

    public ClipHistory(int capacity = DefaultCapacity)
    {
        _capacity = Math.Clamp(capacity, MinCapacity, MaxCapacity);
    }

    /// <summary>How many entries are kept. Lowering it drops the oldest entries.</summary>
    public int Capacity
    {
        get => _capacity;
        set
        {
            _capacity = Math.Clamp(value, MinCapacity, MaxCapacity);
            Trim();
        }
    }

    /// <summary>The entries, newest first.</summary>
    public IReadOnlyList<ClipEntry> Entries => _entries;

    /// <summary>The newest entry, or null when nothing has been copied yet.</summary>
    public ClipEntry? Newest => _entries.Count > 0 ? _entries[0] : null;

    public void Add(ClipEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        _entries.Remove(entry);
        _entries.Insert(0, entry);
        Trim();
    }

    public void Clear() => _entries.Clear();

    private void Trim()
    {
        if (_entries.Count > _capacity)
        {
            _entries.RemoveRange(_capacity, _entries.Count - _capacity);
        }
    }
}
