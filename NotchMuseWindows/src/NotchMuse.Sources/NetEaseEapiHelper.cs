using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace NotchMuse.Sources;

internal static class NetEaseEapiHelper
{
    private static readonly JsonSerializerOptions JsonOptions = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    // The provider's legacy wire format requires MD5 and AES-ECB with its fixed protocol key.
    [SuppressMessage("Security", "CA5351:Do Not Use Broken Cryptographic Algorithms",
        Justification = "MD5 is required for NetEase EAPI request framing, not for local security.")]
    [SuppressMessage("Security", "CA5358:Do Not Use Unsafe Cipher Modes",
        Justification = "The NetEase EAPI endpoint requires AES-128-ECB with PKCS7 padding.")]
    internal static Dictionary<string, string> EncryptParams(string url, Dictionary<string, string> data)
    {
        var json = JsonSerializer.Serialize(data, JsonOptions);
        var digest = Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes($"nobody{url}use{json}md5forencrypt")))
            .ToLowerInvariant();
        var payload = Encoding.UTF8.GetBytes($"{url}-36cd479b6b5-{json}-36cd479b6b5-{digest}");
        using var aes = Aes.Create();
        aes.Key = "e82ckenh8dichen8"u8.ToArray();
        return new Dictionary<string, string> { ["params"] = Convert.ToHexString(aes.EncryptEcb(payload, PaddingMode.PKCS7)) };
    }

    internal static Task<JsonNode> PostEapiJsonAsync(HttpLyricsSource source, string url,
        Dictionary<string, string> data, CancellationToken ct)
    {
        var path = new Uri(url).AbsolutePath.Replace("/eapi/", "/api/", StringComparison.Ordinal);
        return source.JsonAsync(url, ct, new FormUrlEncodedContent(EncryptParams(path, data)), "https://music.163.com/");
    }
}
