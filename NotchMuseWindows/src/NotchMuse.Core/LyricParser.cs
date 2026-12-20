using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace NotchMuse.Core;

public static partial class LyricParser
{
    [GeneratedRegex(@"\[(\d{1,3}):(\d{2}(?:\.\d{1,3})?)\]")]
    private static partial Regex Stamp();
    [GeneratedRegex(@"^\[(?:ti|ar|al|by|offset):[^\]]*\]$", RegexOptions.IgnoreCase)]
    private static partial Regex HeaderTag();
    [GeneratedRegex(@"^(?:作词|作曲|编曲|制作人|混音|母带|和声|监制|出品|策划|统筹|文案|宣传|版权|OP|SP|Lyrics by|Composed by|Arranged by|Produced by)(?:\s*[:：]|\s+)", RegexOptions.IgnoreCase)]
    private static partial Regex CreditPrefix();
    [GeneratedRegex(@"\[[^\]]*\]")]
    private static partial Regex StrayTag();
    [GeneratedRegex(@"<(\d{1,3}):(\d{2}(?:\.\d{1,3})?)>")]
    private static partial Regex InlineStamp();
    [GeneratedRegex(@"\[offset:([+-]?\d+)\]", RegexOptions.IgnoreCase)]
    private static partial Regex OffsetTag();
    [GeneratedRegex(@"^\[(\d+),(\d+)\](.*)$")]
    private static partial Regex RichLine();
    [GeneratedRegex(@"<(\d+),(\d+),\d+>([^<]*)")]
    private static partial Regex KrcWord();
    [GeneratedRegex(@"\((\d+),(\d+),\d+\)([^\(]*)")]
    private static partial Regex YrcWord();
    private static double Time(Match m) => double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) * 60
        + double.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);

    public static LyricDocument Parse(string text)
    {
        text = text.TrimStart('\uFEFF').Replace("\r", "");
        var offsetMatch = OffsetTag().Match(text);
        var offset = offsetMatch.Success ? double.Parse(offsetMatch.Groups[1].Value, CultureInfo.InvariantCulture) / 1000 : 0;
        var lines = new List<LyricLine>();
        var primaryStarts = new List<double>();
        foreach (var row in text.Split('\n'))
        {
            var stamps = Stamp().Matches(row);
            if (stamps.Count == 0) continue;
            // Only bracket timestamps preceding the vocal body represent repeated lines.
            var bodyStart = stamps[0].Index + stamps[0].Length;
            var starts = new List<double> { Time(stamps[0]) };
            primaryStarts.Add(starts[0]);
            foreach (Match next in stamps.Cast<Match>().Skip(1))
            {
                if (next.Index != bodyStart) break;
                starts.Add(Time(next)); bodyStart += next.Length;
            }
            var body = row[bodyStart..].Trim();
            var wordStamps = InlineStamp().Matches(body);
            var words = new List<LyricWord>();
            for (var i = 0; i < wordStamps.Count; i++)
            {
                var m = wordStamps[i]; var next = i + 1 < wordStamps.Count ? wordStamps[i + 1] : null;
                var content = body[(m.Index + m.Length)..(next?.Index ?? body.Length)];
                if (content.Length > 0 && next is not null && Time(next) >= Time(m))
                    words.Add(new(Time(m), Time(next), content));
            }
            var plain = InlineStamp().Replace(body, "");
            foreach (var start in starts)
            {
                var delta = start - starts[0];
                var shifted = words.Select(w => w with { Start = w.Start + delta, End = w.End + delta }).ToArray();
                lines.Add(new(start, plain, wordStamps.Count > 1 ? Time(wordStamps[^1]) + delta : null, shifted));
            }
        }
        return new(lines.OrderBy(l => l.Start).ToArray(), offset, LyricDocument.BackwardStarts(primaryStarts));
    }

    private static readonly XNamespace TtmlMetadataNamespace = "http://www.w3.org/ns/ttml#metadata";
    private static readonly XNamespace AmllNamespace = "http://www.example.com/ns/amll";
    private static readonly XNamespace ITunesNamespace = "http://music.apple.com/lyric-ttml-internal";

    public static LyricDocument ParseTtml(string text, string provider = "AMLL")
    {
        LyricDocument Empty() => new([]) { Ttml = new(provider, new Dictionary<string, string[]>(), null) };
        XDocument xml;
        try
        {
            using var input = new StringReader(text.TrimStart('\uFEFF'));
            using var reader = XmlReader.Create(input, new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 2 * 1024 * 1024
            });
            xml = XDocument.Load(reader, LoadOptions.PreserveWhitespace);
        }
        catch (XmlException) { return Empty(); }

        if (xml.Root is not { Name.LocalName: "tt" } root || Elements(root, "body").FirstOrDefault() is not { } body)
            return Empty();
        var metadata = Elements(Elements(root, "head").FirstOrDefault(), "metadata").FirstOrDefault();
        var fields = (metadata?.Elements(AmllNamespace + "meta") ?? [])
            .Select(meta => (Key: (string?)meta.Attribute("key"), Value: (string?)meta.Attribute("value")))
            .Where(pair => !string.IsNullOrEmpty(pair.Key) && !string.IsNullOrEmpty(pair.Value))
            .GroupBy(pair => pair.Key!)
            .ToDictionary(group => group.Key, group => group.Select(pair => pair.Value!).ToArray());
        var subtitles = Elements(metadata, "iTunesMetadata")
            .SelectMany(node => Elements(node, "translations"))
            .SelectMany(node => Elements(node, "translation"))
            .Where(node => (string?)node.Attribute("type") == "subtitle")
            .SelectMany(track => Elements(track, "text").Select(node => (
                Key: (string?)node.Attribute("for"), Language: (string?)track.Attribute(XNamespace.Xml + "lang") ?? "",
                Text: string.Concat(TtmlPieces(node).Select(piece => piece.Text)))))
            .Where(row => row.Key is not null)
            .ToLookup(row => row.Key!, row => (row.Language, row.Text));

        var lines = new List<LyricLine>();
        foreach (var row in TtmlRows(body))
        {
            if (TtmlTime((string?)row.Attribute("begin")) is not { } start ||
                TtmlTime((string?)row.Attribute("end")) is not { } end || end <= start)
                continue;
            var translations = Elements(row, "span").Where(node => TtmlRole(node) == "x-translation")
                .Select(node => (Language: (string?)node.Attribute(XNamespace.Xml + "lang") ?? "",
                    Text: string.Concat(TtmlPieces(node).Select(piece => piece.Text))))
                .Concat(subtitles[(string?)row.Attribute(ITunesNamespace + "key") ?? ""])
                .Where(value => !string.IsNullOrWhiteSpace(value.Text)).ToArray();
            var translation = (translations.FirstOrDefault(value => value.Language.StartsWith("zh", StringComparison.OrdinalIgnoreCase)).Text
                ?? translations.FirstOrDefault().Text)?.Trim();
            var pieces = TtmlPieces(row).ToArray();
            var content = string.Concat(pieces.Select(piece => piece.Text)).Trim();
            if (content.Length == 0) continue;
            var words = new List<LyricWord>();
            var spaces = "";
            foreach (var piece in pieces)
            {
                if (piece.Begin is { } begin && piece.End is { } wordEnd && wordEnd > begin)
                {
                    words.Add(new(begin, wordEnd, words.Count == 0 ? piece.Text.TrimStart() : spaces + piece.Text));
                    spaces = "";
                }
                else if (string.IsNullOrWhiteSpace(piece.Text)) spaces += piece.Text;
                else { words.Clear(); break; }
            }
            if (words.Count > 0) words[^1] = words[^1] with { Text = words[^1].Text.TrimEnd() };
            var valid = words.Select((word, i) => word.Start >= start && word.End <= end + .001 &&
                (i == 0 || word.Start >= words[i - 1].End - .001)).All(value => value)
                && string.Concat(words.Select(word => word.Text)) == content;
            lines.Add(new(start, content, end, valid ? words : [], translation));
        }
        return lines.Count == 0 ? Empty() : new(lines.OrderBy(line => line.Start).ToArray(),
            RawBackwardStarts: LyricDocument.BackwardStarts(lines.Select(line => line.Start)))
        {
            Ttml = new(provider, fields, TtmlTime((string?)body.Attribute("dur")))
        };
    }

    private static IEnumerable<XElement> Elements(XElement? parent, string name) =>
        parent?.Elements().Where(node => node.Name.LocalName == name) ?? [];

    private static string? TtmlRole(XElement node) =>
        (string?)node.Attribute(TtmlMetadataNamespace + "role") is { } role && role is ("x-bg" or "x-translation" or "x-roman") ? role : null;

    private static IEnumerable<XElement> TtmlRows(XElement parent, int depth = 0)
    {
        if (depth >= 32) yield break;
        foreach (var node in parent.Elements())
        {
            if (TtmlRole(node) is not null) continue;
            if (node.Name.LocalName == "p") yield return node;
            if (node.Name.LocalName == "div")
                foreach (var row in TtmlRows(node, depth + 1)) yield return row;
        }
    }

    private static IEnumerable<(string Text, double? Begin, double? End)> TtmlPieces(XElement node, int depth = 0)
    {
        if (depth >= 32) yield break;
        foreach (var child in node.Nodes())
        {
            if (child is XElement element)
            {
                if (TtmlRole(element) is not null) continue;
                var pieces = TtmlPieces(element, depth + 1);
                if (element.Name.LocalName == "span" && TtmlTime((string?)element.Attribute("begin")) is { } begin &&
                    TtmlTime((string?)element.Attribute("end")) is { } end)
                {
                    var content = string.Concat(pieces.Select(piece => piece.Text));
                    if (content.Length > 0) yield return (content, begin, end);
                }
                else
                    foreach (var piece in pieces) yield return piece;
            }
            else if (child is XText value &&
                !(string.IsNullOrWhiteSpace(value.Value) && (value.Value.Contains('\r') || value.Value.Contains('\n'))))
                yield return (Regex.Replace(value.Value, @"[ \t]*[\r\n]+[ \t]*", " "), null, null);
        }
    }

    private static double? TtmlTime(string? raw)
    {
        if (raw is null || !Regex.IsMatch(raw, @"\A(?:[0-9]+:){0,2}[0-9]+(?:\.[0-9]+)?s?\z") ||
            (raw.EndsWith('s') && raw.Contains(':'))) return null;
        var result = 0d;
        var parts = raw.TrimEnd('s').Split(':');
        for (var i = 0; i < parts.Length; i++)
        {
            if (!double.TryParse(parts[i], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number) ||
                (i > 0 && number >= 60)) return null;
            result = result * 60 + number;
        }
        return double.IsFinite(result) ? result : null;
    }

    public static LyricDocument ParsePlain(string text)
    {
        text = text.TrimStart('\uFEFF').Replace("\r", "");
        if (Stamp().IsMatch(text))
            return new([]);

        var lines = new List<LyricLine>();
        foreach (var raw in text.Split('\n'))
        {
            var trimmed = raw.Trim();
            if (trimmed.Length == 0)
                continue;
            if (trimmed.StartsWith('{') && trimmed.EndsWith('}'))
                continue;
            if (HeaderTag().IsMatch(trimmed) || CreditPrefix().IsMatch(trimmed))
                continue;

            var line = StrayTag().Replace(trimmed, "").Trim();
            if (line.Length == 0)
                continue;

            lines.Add(new(-1, line));
        }

        return lines.Count >= 6 ? new(lines) : new([]);
    }

    public static LyricDocument ParseRich(string text, bool krc)
    {
        text = text.TrimStart('\uFEFF').Replace("\r", "");
        var lines = new List<LyricLine>();
        foreach (var row in text.Split('\n'))
        {
            var m = RichLine().Match(row);
            if (!m.Success) continue;
            var start = double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) / 1000;
            var duration = double.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture) / 1000;
            var regex = krc ? KrcWord() : YrcWord();
            var words = regex.Matches(m.Groups[3].Value).Select(w =>
            {
                var s = double.Parse(w.Groups[1].Value, CultureInfo.InvariantCulture) / 1000 + (krc ? start : 0);
                return new LyricWord(s, s + double.Parse(w.Groups[2].Value, CultureInfo.InvariantCulture) / 1000, w.Groups[3].Value);
            }).ToArray();
            if (words.Length > 0)
            {
                // Provider word ends can extend beyond the declared row end. Retain
                // the vocal line and its real starts; malformed rich timing is downgraded.
                var valid = words.All(w => w.Start >= start && w.End >= w.Start && w.End <= start + duration + .002);
                lines.Add(new(start, string.Concat(words.Select(w => w.Text)), start + duration, valid ? words : null));
            }
        }
        return new(lines.OrderBy(l => l.Start).ToArray(), RawBackwardStarts: LyricDocument.BackwardStarts(lines.Select(l => l.Start)));
    }
}
