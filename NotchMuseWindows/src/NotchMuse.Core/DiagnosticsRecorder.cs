using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace NotchMuse.Core;

public static class BuildProfile
{
    public static bool IsTestVersion(string? version, string? profileOverride = null) =>
        (version ?? "").Split('+')[0].Contains('-', StringComparison.Ordinal) ||
        !string.IsNullOrWhiteSpace(profileOverride);

    public static string ResolveDataDirectory(string localAppDataRoot, bool isTestBuild) =>
        Path.Combine(localAppDataRoot, isTestBuild ? "NotchMuse-Test" : "NotchMuse");
}

public sealed record DiagnosticSourceEntry(
    string Provider,
    string Status,
    bool HasCandidate,
    double ElapsedMs,
    string? Error,
    string? RejectReason,
    int? MatcherScore = null,
    double? CandidateDuration = null);

public sealed record DiagnosticsSnapshot(
    string AppVersion,
    string OsDescription,
    string ProcessArchitecture,
    string PlayerLabel,
    string PlayerVersion,
    string? SourceAppUserModelId,
    string PlaybackStatus,
    double? RawPlaybackRate,
    double EffectiveRate,
    double RawStartTimeSeconds,
    double RawEndTimeSeconds,
    double RawPositionSeconds,
    DateTimeOffset LastUpdatedTimeUtc,
    string? RawTitle,
    string? RawArtist,
    string? RawAlbum,
    string? CleanTitle,
    string? CleanArtist,
    string? CleanAlbum,
    string? Platform,
    double ComputedPositionSeconds,
    double EffectiveDurationSeconds,
    ProgressMode ProgressMode,
    DurationSource DurationSource,
    string? WinnerProvider,
    string? WinnerId,
    string? WinnerTitle,
    string? WinnerArtist,
    string? WinnerAlbum,
    double? WinnerDuration,
    string? SelectionReason,
    double? EstimatedDuration,
    IReadOnlyList<DiagnosticSourceEntry> Sources,
    string? SeekStatusNote = null);

public sealed class DiagnosticsRecorder
{
    private const string Unavailable = "unavailable";
    private const string Redacted = "[redacted]";
    private const int MaxEvents = 300;

    private static readonly TimeSpan DefaultDuration = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan RedactionTimeout = TimeSpan.FromMilliseconds(250);
    private const RegexOptions RedactionOptions = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

    private static readonly Regex CredentialHeaders = new(
        """(?<![\p{L}\p{N}_-])(?:cookie|authorization)[ \t]*[:=][^\r\n]*(?:(?:\r\n|\r|\n)[ \t]+[^\r\n]*)*""",
        RedactionOptions,
        RedactionTimeout);

    private static readonly Regex CredentialFields = new(
        """
        (?<![\p{L}\p{N}_-])
        (?:
            "(?:access_token|refresh_token|client_secret|cookie|authorization|password|secret)"
          | '(?:access_token|refresh_token|client_secret|cookie|authorization|password|secret)'
          | (?:access_token|refresh_token|client_secret|cookie|authorization|password|secret)
        )
        \s*[:=]\s*
        (?:
            "(?:\\[\s\S]|[^"\\])*(?:"|\\?\z)
          | '(?:\\[\s\S]|[^'\\])*(?:'|\\?\z)
          | [^\s,;&}\]]*
        )
        """,
        RedactionOptions | RegexOptions.IgnorePatternWhitespace,
        RedactionTimeout);

    private static readonly Regex Urls = new(
        """(?:https?|file)://[^\s<>"']*""",
        RedactionOptions,
        RedactionTimeout);

    private static readonly Regex Emails = new(
        """[\p{L}\p{N}.!#$%&'*+/=?^_`{|}~-]+@(?:\[[^\]\s]+\]|[\p{L}\p{N}](?:[\p{L}\p{N}-]*[\p{L}\p{N}])?(?:\.[\p{L}\p{N}](?:[\p{L}\p{N}-]*[\p{L}\p{N}])?)*)""",
        RedactionOptions,
        RedactionTimeout);

    private static readonly (string AppIdPart, string ProcessName)[] KnownPlayerProcesses =
    [
        ("cloudmusic", "cloudmusic"),
        ("netease", "cloudmusic"),
        ("kugou", "kugou"),
        ("qishui", "qishui"),
        ("qishui", "sodamusic"),
        ("qishui", "luna"),
        ("sodamusic", "sodamusic"),
        ("sodamusic", "qishui"),
        ("sodamusic", "luna"),
        ("luna", "luna"),
        ("luna", "sodamusic"),
        ("luna", "qishui"),
        ("qqmusic", "qqmusic"),
        ("spotify", "spotify"),
        ("applemusic", "applemusic"),
        ("itunes", "itunes"),
        ("msedge", "msedge"),
        ("microsoftedge", "msedge"),
        ("chrome", "chrome"),
        ("chromium", "chromium"),
        ("firefox", "firefox"),
        ("brave", "brave"),
        ("vivaldi", "vivaldi"),
        ("opera", "opera")
    ];

    private readonly object sync = new();
    private readonly List<RecordingEvent> events = new();
    private DateTimeOffset? startedAtUtc;
    private TimeSpan recordingDuration;

    public bool IsRecording
    {
        get
        {
            lock (sync)
                return startedAtUtc.HasValue;
        }
    }

    public static string Sanitize(string? value)
    {
        if (string.IsNullOrEmpty(value))
            return string.Empty;

        try
        {
            var sanitized = CredentialHeaders.Replace(value, Redacted);
            sanitized = CredentialFields.Replace(sanitized, Redacted);
            sanitized = Urls.Replace(sanitized, Redacted);
            return Emails.Replace(sanitized, Redacted);
        }
        catch (RegexMatchTimeoutException)
        {
            return Redacted;
        }
    }

    public static string ResolvePlayerVersion(string? appId)
    {
        if (string.IsNullOrWhiteSpace(appId))
            return Unavailable;

        try
        {
            var id = appId.Trim();
            var processNames = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            AddProcessName(id);
            var separator = id.LastIndexOf('!');
            if (separator >= 0)
                AddProcessName(id[(separator + 1)..]);

            foreach (var (appIdPart, processName) in KnownPlayerProcesses)
            {
                if (id.Contains(appIdPart, StringComparison.OrdinalIgnoreCase))
                    AddProcessName(processName);
            }

            foreach (var processName in processNames)
            {
                Process[] processes;
                try
                {
                    processes = Process.GetProcessesByName(processName);
                }
                catch (Exception)
                {
                    continue;
                }

                string? version = null;
                foreach (var process in processes)
                {
                    try
                    {
                        if (version is null)
                        {
                            using var module = process.MainModule;
                            var productVersion = module?.FileVersionInfo?.ProductVersion;
                            if (!string.IsNullOrWhiteSpace(productVersion))
                                version = productVersion;
                        }
                    }
                    catch (Exception)
                    {
                        // The process can exit or deny access before its module is read.
                    }
                    finally
                    {
                        process.Dispose();
                    }
                }

                if (version is not null)
                    return version;
            }

            void AddProcessName(string candidate)
            {
                var pathSeparator = Math.Max(candidate.LastIndexOf('/'), candidate.LastIndexOf('\\'));
                var name = candidate[(pathSeparator + 1)..].Trim();
                if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                    name = name[..^4];

                if (name.Length > 0 && !name.Contains('!') && seen.Add(name))
                    processNames.Add(name);
            }
        }
        catch (Exception)
        {
            return Unavailable;
        }

        return Unavailable;
    }

    public static string FormatSnapshot(DiagnosticsSnapshot snapshot, DateTimeOffset nowUtc)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        var report = new StringBuilder();
        report.AppendLine("NotchMuse diagnostics");
        Write("CapturedAtUtc", nowUtc);

        report.AppendLine().AppendLine("[Environment]");
        Write(nameof(snapshot.AppVersion), snapshot.AppVersion);
        Write(nameof(snapshot.OsDescription), snapshot.OsDescription);
        Write(nameof(snapshot.ProcessArchitecture), snapshot.ProcessArchitecture);

        report.AppendLine().AppendLine("[Player]");
        Write(nameof(snapshot.PlayerLabel), snapshot.PlayerLabel);
        Write(nameof(snapshot.PlayerVersion), snapshot.PlayerVersion);
        Write(nameof(snapshot.SourceAppUserModelId), snapshot.SourceAppUserModelId);
        Write(nameof(snapshot.PlaybackStatus), snapshot.PlaybackStatus);

        report.AppendLine().AppendLine("[Playback clock]");
        Write(nameof(snapshot.RawPlaybackRate), snapshot.RawPlaybackRate);
        Write(nameof(snapshot.EffectiveRate), snapshot.EffectiveRate);
        Write(nameof(snapshot.RawStartTimeSeconds), snapshot.RawStartTimeSeconds);
        Write(nameof(snapshot.RawEndTimeSeconds), snapshot.RawEndTimeSeconds);
        Write(nameof(snapshot.RawPositionSeconds), snapshot.RawPositionSeconds);
        Write(nameof(snapshot.LastUpdatedTimeUtc), snapshot.LastUpdatedTimeUtc);
        Write(nameof(snapshot.ComputedPositionSeconds), snapshot.ComputedPositionSeconds);
        Write(nameof(snapshot.EffectiveDurationSeconds), snapshot.EffectiveDurationSeconds);
        Write(nameof(snapshot.ProgressMode), snapshot.ProgressMode);
        Write(nameof(snapshot.DurationSource), snapshot.DurationSource);
        if (snapshot.SeekStatusNote is not null)
            Write(nameof(snapshot.SeekStatusNote), snapshot.SeekStatusNote);

        report.AppendLine().AppendLine("[Track metadata]");
        Write(nameof(snapshot.RawTitle), snapshot.RawTitle);
        Write(nameof(snapshot.RawArtist), snapshot.RawArtist);
        Write(nameof(snapshot.RawAlbum), snapshot.RawAlbum);
        Write(nameof(snapshot.CleanTitle), snapshot.CleanTitle);
        Write(nameof(snapshot.CleanArtist), snapshot.CleanArtist);
        Write(nameof(snapshot.CleanAlbum), snapshot.CleanAlbum);
        Write(nameof(snapshot.Platform), snapshot.Platform);

        report.AppendLine().AppendLine("[Lyrics selection]");
        Write(nameof(snapshot.WinnerProvider), snapshot.WinnerProvider);
        Write(nameof(snapshot.WinnerId), snapshot.WinnerId);
        Write(nameof(snapshot.WinnerTitle), snapshot.WinnerTitle);
        Write(nameof(snapshot.WinnerArtist), snapshot.WinnerArtist);
        Write(nameof(snapshot.WinnerAlbum), snapshot.WinnerAlbum);
        Write(nameof(snapshot.WinnerDuration), snapshot.WinnerDuration);
        Write(nameof(snapshot.SelectionReason), snapshot.SelectionReason);
        Write(nameof(snapshot.EstimatedDuration), snapshot.EstimatedDuration);

        report.AppendLine().AppendLine("[Sources]");
        Write(nameof(snapshot.Sources), snapshot.Sources.Count);
        foreach (var source in snapshot.Sources)
        {
            report.AppendLine();
            Write(nameof(source.Provider), source.Provider, "  ");
            Write(nameof(source.Status), source.Status, "  ");
            Write(nameof(source.HasCandidate), source.HasCandidate, "  ");
            Write(nameof(source.ElapsedMs), source.ElapsedMs, "  ");
            Write(nameof(source.Error), source.Error, "  ");
            Write(nameof(source.RejectReason), source.RejectReason, "  ");
            Write(nameof(source.MatcherScore), source.MatcherScore, "  ");
            Write(nameof(source.CandidateDuration), source.CandidateDuration, "  ");
        }

        return report.ToString();

        void Write(string name, object? value, string indent = "")
        {
            var text = value switch
            {
                null => Unavailable,
                DateTimeOffset timestamp => FormatUtc(timestamp),
                IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
                _ => value.ToString()
            };
            report.Append(indent).Append(name).Append(": ").AppendLine(Sanitize(text));
        }
    }

    public void StartRecording(DateTimeOffset nowUtc, TimeSpan? duration = null)
    {
        lock (sync)
        {
            recordingDuration = duration ?? DefaultDuration;
            if (recordingDuration < TimeSpan.Zero)
                recordingDuration = TimeSpan.Zero;

            events.Clear();
            startedAtUtc = nowUtc;
        }
    }

    public int RemainingSeconds(DateTimeOffset nowUtc)
    {
        lock (sync)
        {
            if (startedAtUtc is not { } start)
                return 0;

            var elapsed = nowUtc > start ? nowUtc - start : TimeSpan.Zero;
            var seconds = Math.Ceiling((recordingDuration - elapsed).TotalSeconds);
            return (int)Math.Clamp(seconds, 0, int.MaxValue);
        }
    }

    public bool IsExpired(DateTimeOffset nowUtc)
    {
        lock (sync)
            return startedAtUtc is { } start && nowUtc - start >= recordingDuration;
    }

    public void RecordEvent(string kind, string detail, DateTimeOffset nowUtc)
    {
        lock (sync)
        {
            if (startedAtUtc is not { } start || nowUtc < start ||
                nowUtc - start >= recordingDuration || events.Count >= MaxEvents)
                return;

            events.Add(new RecordingEvent(nowUtc, Sanitize(kind), Sanitize(detail)));
        }
    }

    public string StopAndFormat(DiagnosticsSnapshot currentSnapshot, DateTimeOffset nowUtc)
    {
        ArgumentNullException.ThrowIfNull(currentSnapshot);

        DateTimeOffset? start;
        RecordingEvent[] recordedEvents;
        lock (sync)
        {
            start = startedAtUtc;
            recordedEvents = events.ToArray();
            startedAtUtc = null;
            events.Clear();
        }

        var snapshotText = FormatSnapshot(currentSnapshot, nowUtc);
        if (start is null)
            return snapshotText;

        var report = new StringBuilder(snapshotText);
        report.AppendLine().AppendLine("[Recording]");
        report.Append("StartedAtUtc: ").AppendLine(FormatUtc(start.Value));
        report.Append("StoppedAtUtc: ").AppendLine(FormatUtc(nowUtc));
        report.Append("Events: ").AppendLine(recordedEvents.Length.ToString(CultureInfo.InvariantCulture));
        foreach (var entry in recordedEvents)
        {
            report.Append(FormatUtc(entry.TimeUtc)).Append(' ')
                .Append(entry.Kind).Append(": ").AppendLine(entry.Detail);
        }

        return report.ToString();
    }

    private static string FormatUtc(DateTimeOffset timestamp) =>
        timestamp.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture);

    private sealed record RecordingEvent(DateTimeOffset TimeUtc, string Kind, string Detail);
}
