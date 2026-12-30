using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Content.Shared.Chat;

namespace Content.Server._BW.Translation;

/// <summary>
/// Called on the game thread. Each distinct line has one pending request, even on station radio.
/// Only the already audible text is sent to the local LibreTranslate instance.
/// </summary>
internal sealed class ChatTranslator(HttpClient http, Action<string> warn)
{
    private const int MaxPending = 32;
    private const int CacheSize = 1024;
    private readonly Dictionary<(string Text, string Target), Task<string?>> _pending = new();
    private readonly Dictionary<(string Text, string Target), string> _cache = new();
    private readonly Queue<(string Text, string Target)> _order = new();
    private long _retryAfter;
    private long _clearAt;

    public static string? Target(ChatChannel channel, string text, bool incoming, bool outgoing)
    {
        if ((!incoming && !outgoing) || text.Length is 0 or > 512 ||
            channel is not (ChatChannel.Local or ChatChannel.Whisper or ChatChannel.Radio or ChatChannel.OOC or ChatChannel.LOOC))
            return null;

        var russian = 0;
        var english = 0;
        foreach (var c in text)
        {
            if (c is >= 'А' and <= 'я' or 'Ё' or 'ё')
                russian++;
            else if (char.IsAsciiLetter(c))
                english++;
        }

        if (russian > 0 && russian >= english)
            return incoming ? "en" : null;

        return outgoing && english > 0 ? "ru" : null;
    }

    public async Task<string?> TranslateAsync(string text, string target)
    {
        var key = (text, target);
        var now = Environment.TickCount64;
        if (now >= _clearAt)
        {
            _cache.Clear();
            _order.Clear();
            _clearAt = now + 300_000;
        }

        if (_cache.TryGetValue(key, out var cached))
            return cached;
        if (_pending.TryGetValue(key, out var pending))
            return await pending;
        if (_pending.Count >= MaxPending || now < _retryAfter)
            return null;

        var request = RequestAsync(text, target);
        _pending.Add(key, request);
        try
        {
            var result = await request;
            if (result == null)
                return null;

            if (_order.Count >= CacheSize)
                _cache.Remove(_order.Dequeue());
            _order.Enqueue(key);
            _cache.Add(key, result);
            return result;
        }
        finally
        {
            _pending.Remove(key);
        }
    }

    private async Task<string?> RequestAsync(string text, string target)
    {
        try
        {
            var source = target == "en" ? "ru" : "en";
            using var response = await http.PostAsJsonAsync("http://127.0.0.1:5005/translate",
                new { q = text, source, target, format = "text" });
            response.EnsureSuccessStatusCode();
            var json = await response.Content.ReadFromJsonAsync<JsonElement>();
            if (json.ValueKind != JsonValueKind.Object ||
                !json.TryGetProperty("translatedText", out var value) || value.ValueKind != JsonValueKind.String)
                throw new JsonException();

            var result = value.GetString()!.ReplaceLineEndings(" ").Trim();
            return result.Length is > 0 and <= 1024 && result != text ? result : null;
        }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException or JsonException or NotSupportedException)
        {
            if (Environment.TickCount64 >= _retryAfter)
            {
                _retryAfter = Environment.TickCount64 + 15_000;
                warn($"LibreTranslate unavailable ({e.GetType().Name}). Pausing translation for 15 seconds.");
            }
            return null;
        }
    }
}
