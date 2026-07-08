using Microsoft.Extensions.AI;
using System.Runtime.CompilerServices;
using System.Text.Json;

namespace Retriva.Api.Services;

public class GeminiChatClient : IChatClient
{
    private readonly HttpClient _httpClient;
    private readonly string _apiKey;
    private readonly string _model;

    public GeminiChatClient(HttpClient httpClient, string apiKey, string model = "gemini-2.5-flash")
    {
        _httpClient = httpClient;
        _apiKey = apiKey;
        _model = model;
    }

    public async Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        var messageList = messages.ToList();

        var contents = messageList
            .Where(m => m.Role != ChatRole.System && !string.IsNullOrWhiteSpace(m.Text))
            .Select(m => new
            {
                role = m.Role == ChatRole.User ? "user" : "model",
                parts = new[] { new { text = m.Text } }
            }).ToList();

        var systemInstructionMessage = messageList.FirstOrDefault(m => m.Role == ChatRole.System);

        var requestData = new Dictionary<string, object>
        {
            { "contents", contents },
            { "generationConfig", new { temperature = options?.Temperature ?? 0.2f } }
        };

        if (systemInstructionMessage != null && !string.IsNullOrWhiteSpace(systemInstructionMessage.Text))
        {
            requestData.Add("systemInstruction", new { parts = new[] { new { text = systemInstructionMessage.Text } } });
        }

        var url = $"https://generativelanguage.googleapis.com/v1beta/models/{_model}:generateContent?key={_apiKey}";

        var serializerOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        var response = await _httpClient.PostAsJsonAsync(url, requestData, serializerOptions, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var errorJson = await response.Content.ReadAsStringAsync(cancellationToken);
            Console.WriteLine("====================================================");
            Console.WriteLine($"[Kritik Google Yanıtı]: {response.StatusCode}");
            Console.WriteLine($"[İstek Atılan URL]: {url}");
            Console.WriteLine($"[Hata Detayı]: {errorJson}");
            Console.WriteLine("====================================================");
        }

        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: cancellationToken);

        string textResponse = json.GetProperty("candidates")[0]
                                  .GetProperty("content")
                                  .GetProperty("parts")[0]
                                  .GetProperty("text")
                                  .GetString() ?? "Cevap alınamadı.";

        return new ChatResponse(new ChatMessage(ChatRole.Assistant, textResponse));
    }

    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
                IEnumerable<ChatMessage> messages,
                ChatOptions? options = null,
                [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var response = await GetResponseAsync(messages, options, cancellationToken);
        yield return new ChatResponseUpdate();
    }

    public void Dispose() => _httpClient.Dispose();
    public object? GetService(Type serviceType, object? serviceKey = null) => null;
}