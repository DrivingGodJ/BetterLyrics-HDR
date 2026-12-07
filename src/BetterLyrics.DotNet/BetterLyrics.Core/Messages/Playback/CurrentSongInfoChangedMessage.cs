using BetterLyrics.Core.Models;
using CommunityToolkit.Mvvm.Messaging.Messages;

namespace BetterLyrics.Core.Messages.Playback;

public sealed class CurrentSongInfoChangedMessage(SongInfo value, bool isMetadataOnly = false) : ValueChangedMessage<SongInfo>(value)
{
    public bool IsMetadataOnly { get; } = isMetadataOnly;
}

