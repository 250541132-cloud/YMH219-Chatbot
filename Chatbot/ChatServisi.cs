using System.Net.Http.Json;
using System.Text.Json;

namespace Chatbot;

public class ChatServisi : IDisposable
{
    private const string Endpoint = "http://localhost:11434/api/chat";
    private const string SystemPrompt =
        "Sen yardımsever bir ders asistanısın. Kısa, anlaşılır ve Türkçe cevap ver.";

    private readonly HttpClient _http;
    private readonly List<ChatTurn> _history = new();

    public string Model { get; set; }
    public IReadOnlyList<ChatTurn> History => _history;

    public ChatServisi(string model = "gemma3:4b")
    {
        Model = model;
        _http = new HttpClient { Timeout = TimeSpan.FromMinutes(2) };
        ClearHistory();
    }

    // Geçmişi temizler, sistem talimatını (bota rol verme) yeniden ekler
    public void ClearHistory()
    {
        _history.Clear();
        _history.Add(new ChatTurn("system", SystemPrompt));
    }

    public async Task<string> SendAsync(string userMessage, CancellationToken token = default)
    {
        if (string.IsNullOrWhiteSpace(userMessage))
        {
            throw new ArgumentException("Mesaj boş olamaz.");
        }

        _history.Add(new ChatTurn("user", userMessage));

        var body = new
        {
            model = Model,
            stream = false,
            messages = _history.Select(t => new { role = t.Role, content = t.Content }).ToList()
        };

        try
        {
            using HttpResponseMessage response = await _http.PostAsJsonAsync(Endpoint, body, token);

            if (!response.IsSuccessStatusCode)
            {
                string detail = await response.Content.ReadAsStringAsync(token);
                throw new ChatHatasi($"Model hata döndürdü ({(int)response.StatusCode}). {Kisalt(detail)}");
            }

            string json = await response.Content.ReadAsStringAsync(token);
            string answer = ParseAnswer(json);

            _history.Add(new ChatTurn("assistant", answer));
            return answer;
        }
        catch (HttpRequestException ex)
        {
            RollbackLastUser();
            throw new ChatHatasi(
                "Ollama servisine ulaşılamadı. Ollama'nın çalıştığından emin olun (localhost:11434).", ex);
        }
        catch (TaskCanceledException) when (!token.IsCancellationRequested)
        {
            RollbackLastUser();
            throw new ChatHatasi("Model zamanında cevap vermedi. Tekrar deneyin.");
        }
        catch (JsonException ex)
        {
            RollbackLastUser();
            throw new ChatHatasi("Modelden gelen cevap çözümlenemedi.", ex);
        }
        catch (ChatHatasi)
        {
            RollbackLastUser();
            throw;
        }
    }

    // Hata olursa cevapsız kalan kullanıcı mesajını geçmişten çıkarır
    private void RollbackLastUser()
    {
        if (_history.Count > 0 && _history[^1].Role == "user")
        {
            _history.RemoveAt(_history.Count - 1);
        }
    }

    // Ollama cevabı: { "message": { "role": "assistant", "content": "..." }, ... }
    private static string ParseAnswer(string json)
    {
        using JsonDocument doc = JsonDocument.Parse(json);
        JsonElement root = doc.RootElement;

        if (root.TryGetProperty("error", out JsonElement err))
        {
            throw new ChatHatasi($"Model hatası: {err.GetString()}");
        }

        string? content = root.GetProperty("message").GetProperty("content").GetString();

        if (string.IsNullOrWhiteSpace(content))
        {
            throw new ChatHatasi("Model boş cevap döndürdü.");
        }

        return content.Trim();
    }

    private static string Kisalt(string text) =>
        text.Length > 150 ? text[..150] + "..." : text;

    // Geçmişi metin olarak döndürür (dosyaya kaydetmek için)
    public IEnumerable<string> ExportHistory()
    {
        return _history
            .Where(t => t.Role != "system")
            .Select(t => $"[{t.Time:HH:mm:ss}] {(t.Role == "user" ? "Ben" : "Bot")}: {t.Content}");
    }

    public void Dispose() => _http.Dispose();
}

// Kullanıcıya gösterilecek anlaşılır hata
public class ChatHatasi : Exception
{
    public ChatHatasi(string message) : base(message) { }
    public ChatHatasi(string message, Exception inner) : base(message, inner) { }
}