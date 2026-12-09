using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using NotchMuse.Core;
using Xunit;

namespace NotchMuse.Tests;

public sealed class CrossPlatformDifferentialTests
{
    private const string FixtureName = "cross_platform_differential_cases.json";

    private static readonly JsonSerializerOptions InputOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private static readonly JsonSerializerOptions OutputOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    [Fact]
    public void AllDifferentialCasesEvaluateCleanlyAndExportWhenRequested()
    {
        using var fixture = JsonDocument.Parse(File.ReadAllText(FindFixture()));
        var root = fixture.RootElement;
        var cases = root.ValueKind == JsonValueKind.Array ? root : root.GetProperty("cases");
        var results = new List<CaseResult>();
        var caseIds = new HashSet<string>(StringComparer.Ordinal);

        foreach (var row in cases.EnumerateArray())
        {
            var id = RequiredText(row, "id");
            Assert.True(caseIds.Add(id), $"Duplicate differential case id '{id}'.");

            var track = ReadTrack(row.GetProperty("track"));
            var candidates = row.GetProperty("candidates").EnumerateArray()
                .Select(candidate => ReadCandidate(candidate, track))
                .ToArray();

            var candidateScores = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var candidate in candidates)
            {
                Assert.InRange(candidate.MatcherScore, 0, 100);
                candidateScores[candidate.Provider] = candidate.MatcherScore;
            }

            var decision = LyricsSelection.Select(candidates, track);
            var winner = decision.Winner;
            var lines = winner?.Document.Normalized;
            var lineCount = lines?.Count ?? 0;
            double? firstLineTime = lineCount > 0 ? lines![0].Start : null;
            double? lastLineTime = lineCount > 0 ? lines![^1].Start : null;

            Assert.False(string.IsNullOrWhiteSpace(decision.Reason), id);
            Assert.Equal(winner is not null, decision.Reason == "selected");
            Assert.All(decision.Rejected, rejection =>
            {
                Assert.True(candidateScores.ContainsKey(rejection.Key),
                    $"{id}: unexpected rejected provider '{rejection.Key}'.");
                Assert.False(string.IsNullOrWhiteSpace(rejection.Value), id);
            });

            if (LyricsSelection.IsExplicitInstrumental(track.Title))
            {
                Assert.Null(winner);
                Assert.Equal("instrumental_recording", decision.Reason);
            }

            if (candidates.All(candidate => candidate.Document.Lines.Count == 0))
                Assert.Null(winner);

            if (row.TryGetProperty("expectedWinnerProvider", out var expectedProvider) ||
                (row.TryGetProperty("expected", out var expected) &&
                 expected.ValueKind == JsonValueKind.Object &&
                 expected.TryGetProperty("winnerProvider", out expectedProvider)))
            {
                Assert.True(winner?.Provider == expectedProvider.GetString(),
                    $"{id}: expected winner '{expectedProvider.GetString() ?? "(none)"}', " +
                    $"got '{winner?.Provider ?? "(none)"}' ({decision.Reason}).");
            }

            if (winner is not null)
            {
                Assert.Contains(candidates,
                    candidate => candidate.Provider == winner.Provider && candidate.Id == winner.Id);
                Assert.True(lineCount > 0, $"{id}: the winning document has no lines.");
                Assert.True(firstLineTime is double first && lastLineTime is double last &&
                    double.IsFinite(first) && double.IsFinite(last) && first <= last,
                    $"{id}: invalid winning line times.");
            }
            else
            {
                Assert.Equal(0, lineCount);
                Assert.Null(firstLineTime);
                Assert.Null(lastLineTime);
            }

            results.Add(new CaseResult(
                id, candidateScores, winner?.Provider, winner?.Id, decision.Reason,
                decision.Rejected, lineCount, firstLineTime, lastLineTime));
        }

        Assert.True(results.Count >= 12, $"Expected at least 12 cases, got {results.Count}.");

        if (Environment.GetEnvironmentVariable("NOTCHMUSE_DIFF_OUT") is { Length: > 0 } outPath)
        {
            var fullPath = Path.GetFullPath(outPath);
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
            using var output = File.Create(fullPath);
            JsonSerializer.Serialize(output, new DiffResult("Windows_CSharp", results), OutputOptions);
        }
    }

    private static Track ReadTrack(JsonElement track) => new(
        RequiredText(track, "title"),
        RequiredText(track, "artist"),
        OptionalText(track, "album") ?? "",
        track.GetProperty("duration").GetDouble(),
        IsMusicVideo: ReadFlag(track, "isMusicVideo"),
        Platform: OptionalText(track, "platform") ?? "unknown",
        NativeId: OptionalText(track, "nativeId"),
        Isrc: OptionalText(track, "isrc"));

    private static LyricsCandidate ReadCandidate(JsonElement candidate, Track track)
    {
        var title = RequiredText(candidate, "title");
        var artist = RequiredText(candidate, "artist");
        var duration = candidate.GetProperty("duration").GetDouble();
        var evidenceName = OptionalText(candidate, "evidence") ?? "timedLyrics";

        var evidence = evidenceName.Replace("_", "", StringComparison.Ordinal).ToLowerInvariant() switch
        {
            "timedlyrics" => LyricsEvidence.TimedLyrics,
            "instrumental" => LyricsEvidence.Instrumental,
            "usercontribution" => LyricsEvidence.UserContribution,
            _ => throw new JsonException($"Unknown lyrics evidence '{evidenceName}'.")
        };

        return new LyricsCandidate(
            RequiredText(candidate, "provider"),
            RequiredText(candidate, "platform"),
            OptionalText(candidate, "id"),
            title,
            artist,
            OptionalText(candidate, "album"),
            duration,
            ReadDocument(candidate),
            MatcherScore: TrackMatcher.Score(track, title, artist, duration),
            Isrc: OptionalText(candidate, "isrc"),
            LiveIdentityVerified: ReadFlag(candidate, "liveIdentityVerified"),
            Evidence: evidence);
    }

    private static LyricDocument ReadDocument(JsonElement candidate)
    {
        var document = candidate.TryGetProperty("document", out var nested) ? nested : candidate;
        var lines = document.GetProperty("lines").EnumerateArray().Select(ReadLine).ToArray();
        var offset = document.TryGetProperty("offset", out var offsetValue)
            ? offsetValue.GetDouble()
            : 0;
        bool? rawBackwardStarts = document.TryGetProperty("rawBackwardStarts", out var backward) &&
            backward.ValueKind != JsonValueKind.Null ? backward.GetBoolean() : null;

        return new LyricDocument(lines, offset, rawBackwardStarts);
    }

    private static LyricLine ReadLine(JsonElement line)
    {
        if (line.ValueKind == JsonValueKind.Array)
        {
            double? end = line.GetArrayLength() >= 3 && line[2].ValueKind != JsonValueKind.Null
                ? line[2].GetDouble()
                : null;
            return new LyricLine(line[0].GetDouble(),
                line[1].GetString() ?? throw new JsonException("Expected lyric line text."), end);
        }

        return line.Deserialize<LyricLine>(InputOptions)
            ?? throw new JsonException("Expected a lyric line.");
    }

    private static string RequiredText(JsonElement row, string name) =>
        row.GetProperty(name).GetString() ?? throw new JsonException($"Expected text for '{name}'.");

    private static string? OptionalText(JsonElement row, string name) =>
        row.TryGetProperty(name, out var value) ? value.GetString() : null;

    private static bool ReadFlag(JsonElement row, string name) =>
        row.TryGetProperty(name, out var value) && value.ValueKind != JsonValueKind.Null &&
        value.GetBoolean();

    private static string FindFixture()
    {
        var copiedFixture = Path.Combine(AppContext.BaseDirectory, FixtureName);
        if (File.Exists(copiedFixture))
            return copiedFixture;

        // A portable project under /tmp can have both its output and test host outside the repo.
        string?[] searchRoots =
        [
            AppContext.BaseDirectory,
            Environment.CurrentDirectory,
            Environment.GetEnvironmentVariable("NOTCHMUSE_DIFF_REPO_ROOT")
        ];

        foreach (var root in searchRoots)
        {
            if (string.IsNullOrWhiteSpace(root))
                continue;

            for (var directory = new DirectoryInfo(root); directory is not null; directory = directory.Parent)
            {
                var path = Path.Combine(directory.FullName, "scripts", "fixtures", FixtureName);
                if (File.Exists(path))
                    return path;
            }
        }

        throw new FileNotFoundException($"Could not locate {FixtureName}.");
    }

    private sealed record DiffResult(string Platform, IReadOnlyList<CaseResult> Results);

    private sealed record CaseResult(
        string Id,
        IReadOnlyDictionary<string, int> CandidateScores,
        string? WinnerProvider,
        string? WinnerId,
        string Reason,
        IReadOnlyDictionary<string, string> Rejected,
        int LineCount,
        double? FirstLineTime,
        double? LastLineTime);
}
