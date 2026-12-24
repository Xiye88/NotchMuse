using System.Text.Json;
using System.Text.RegularExpressions;

namespace NotchMuse.Core;

public static class FeedbackSubmission
{
    public static readonly Uri Endpoint = new("https://notchmuse.com/api/tools/feedback");

    private static readonly Regex Email = new(
        """^[^\s@<>(),;:"\[\]\\]+@[^\s@<>(),;:"\[\]\\]+\.[^\s@<>(),;:"\[\]\\]{2,}$""",
        RegexOptions.NonBacktracking);

    private static string Limit(string value, int length)
    {
        if (value.Length <= length) return value;
        if (char.IsHighSurrogate(value[length - 1])) length--;
        return value[..length];
    }

    public static byte[] Build(string description, string contact, string type, bool english, string diagnostics = "")
    {
        var feedbackType = type switch
        {
            "missing_lyrics" => type,
            "wrong_lyrics_match" => type,
            "positive" => type,
            _ => "feature_request"
        };
        contact = contact.Trim();
        var email = contact.Length <= 254 && !contact.Any(char.IsControl) && Email.IsMatch(contact)
            ? contact.ToLowerInvariant() : "";
        var message = new string(description.ReplaceLineEndings("\n")
            .Where(c => !char.IsControl(c) || c == '\n').ToArray()).Trim();
        if (email.Length == 0 && contact.Length > 0)
            message += $"\n[Contact: {Limit(SingleLine(contact), 254)}]";
        if (!string.IsNullOrWhiteSpace(diagnostics))
            message += "\n" + SingleLine(diagnostics);

        var payload = new Dictionary<string, string>
        {
            ["tool_name"] = "windows_app",
            ["source_page"] = "/windows/",
            ["page_url"] = "https://notchmuse.com/windows/",
            ["lang"] = english ? "en" : "zh-Hans",
            ["placement"] = "floating",
            ["search_state"] = "",
            ["feedback_type"] = feedbackType,
            ["contact_email"] = email,
            ["message"] = Limit(message, 1000),
        };
        return JsonSerializer.SerializeToUtf8Bytes(payload);
    }

    private static string SingleLine(string value) =>
        new(value.Select(c => char.IsControl(c) ? ' ' : c).ToArray());
}
