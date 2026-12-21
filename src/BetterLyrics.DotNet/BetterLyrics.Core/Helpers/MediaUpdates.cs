namespace BetterLyrics.Core.Helpers;

// Only fields used by Lite affect playback. Players often allocate a fresh thumbnail for every heartbeat.
public readonly record struct MediaSnapshot(
    string? SessionId, string? Title, string? Artist, string? Album, string? TrackId, string? FileName,
    byte[]? Cover)
{
    public bool HasSameCover(MediaSnapshot other) =>
        ReferenceEquals(Cover, other.Cover) || Cover.AsSpan().SequenceEqual(other.Cover);

    public bool Matches(MediaSnapshot other) =>
        SessionId == other.SessionId && Title == other.Title && Artist == other.Artist &&
        Album == other.Album && TrackId == other.TrackId && FileName == other.FileName && HasSameCover(other);
}

public sealed class PlaybackPositionTracker
{
    private double _previous;

    public void Reset() => _previous = 0;

    public bool Update(TimeSpan position, TimeSpan duration)
    {
        var current = position.TotalSeconds;
        if (current < 0) return false;

        var previous = _previous;
        _previous = current;
        var length = duration.TotalSeconds;
        // Sparse timeline updates may miss zero. With a known duration require a sample near
        // the end as well, so a manual jump from the middle doesn't count as a second listen.
        var startWindow = length > 0 ? Math.Min(length / 3, Math.Clamp(length * 0.1, 1, 5)) : 5;
        var nearEnd = length <= 0 || previous >= length - Math.Min(length / 3, 2 * startWindow);
        return nearEnd && current <= startWindow && previous > startWindow && previous - current >= 1;
    }
}
