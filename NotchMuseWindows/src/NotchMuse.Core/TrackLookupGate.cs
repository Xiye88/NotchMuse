namespace NotchMuse.Core;

public sealed class TrackLookupGate
{
    private TrackIdentity? identity;
    private Track? lastLookupTrack;
    private bool hadBoundAlbumMatch;
    private long currentGeneration;

    public (bool TrackChanged, bool ShouldLookup) Evaluate(TrackIdentity? nextIdentity, Track? track)
    {
        var trackChanged = nextIdentity != identity;
        if (trackChanged)
        {
            identity = nextIdentity;
            lastLookupTrack = null;
            hadBoundAlbumMatch = false;
            currentGeneration++;
        }

        if (nextIdentity is null || track is null || string.IsNullOrWhiteSpace(track.Title) ||
            (!track.HasKnownDuration && string.IsNullOrWhiteSpace(track.Artist) && string.IsNullOrWhiteSpace(track.NativeId)))
            return (trackChanged, false);

        var shouldLookup = lastLookupTrack is null ||
            (track.HasKnownDuration && (!lastLookupTrack.HasKnownDuration || Math.Abs(track.Duration - lastLookupTrack.Duration) > 1)) ||
            (!hadBoundAlbumMatch && string.IsNullOrWhiteSpace(lastLookupTrack.Album) && !string.IsNullOrWhiteSpace(track.Album));
        return (trackChanged, shouldLookup);
    }

    public long Start(Track track)
    {
        lastLookupTrack = track;
        return ++currentGeneration;
    }

    public bool TryComplete(long lookupGeneration, LyricsCandidate? candidate)
    {
        if (lookupGeneration != currentGeneration || lastLookupTrack is null) return false;
        hadBoundAlbumMatch = candidate is not null && TrackMatcher.AlbumMatches(candidate.Album, lastLookupTrack);
        return true;
    }

    public void Cancel(long lookupGeneration)
    {
        if (lookupGeneration != currentGeneration) return;
        lastLookupTrack = null;
        currentGeneration++;
    }
}
