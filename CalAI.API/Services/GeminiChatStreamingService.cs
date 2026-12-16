using System.Net;
using System.Text;
using System.Text.Json;
using CalAI.API.Contracts;

namespace CalAI.API.Services;

/// <summary>
/// Streams nutrition coaching responses from Gemini to the HTTP response.
/// </summary>
/// <param name="httpClient">The HTTP client.</param>
/// <param name="configuration">The application configuration.</param>
/// <param name="logger">The logger.</param>
public sealed class GeminiChatStreamingService(
    HttpClient httpClient,
    IConfiguration configuration,
    ILogger<GeminiChatStreamingService> logger)
{
    private const string SystemPrompt =
        "You are CalAI, a personal nutrition coach. You know the user's daily calorie goal, today's consumed calories, and their health goal. Give concise, friendly advice in the same language the user writes in. If the user's language is Vietnamese, answer naturally in Vietnamese. Always finish your answer with complete sentences. For meal suggestions, give concrete food options instead of stopping after an introduction.";

    private const string DefaultModel = "gemini-2.5-flash";
    private const int DefaultMaxOutputTokens = 5000;
    private const int MaxConversationMessages = 8;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    /// <summary>
    /// Streams an assistant response as Server-Sent Events.
    /// </summary>
    /// <param name="request">The chat request.</param>
    /// <param name="response">The HTTP response to write to.</param>
    /// <param name="cancellationToken">A token used to cancel the operation.</param>
    public async Task StreamAsync(ChatRequest request, HttpResponse response, CancellationToken cancellationToken)
    {
        var apiKey = configuration["Gemini:ApiKey"];

        response.ContentType = "text/event-stream";
        response.Headers.CacheControl = "no-cache";

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            await WriteSseMessageAsync(
                response,
                "Gemini API key chưa được cấu hình, nên CalAI Coach chưa thể trả lời.",
                cancellationToken);
            await WriteDoneAsync(response, cancellationToken);
            return;
        }

        var model = configuration["Gemini:Model"];
        if (string.IsNullOrWhiteSpace(model))
        {
            model = DefaultModel;
        }

        var endpoint =
            $"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(model)}:streamGenerateContent?alt=sse";

        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, endpoint);
        httpRequest.Headers.Add("x-goog-api-key", apiKey);
        httpRequest.Content = JsonContent.Create(new
        {
            systemInstruction = new
            {
                parts = new[]
                {
                    new
                    {
                        text = string.IsNullOrWhiteSpace(request.UserProfileContext)
                            ? SystemPrompt
                            : $"{SystemPrompt}\n\nUser context: {request.UserProfileContext}"
                    }
                }
            },
            contents = BuildGeminiContents(request),
            generationConfig = new
            {
                maxOutputTokens = configuration.GetValue("Gemini:MaxOutputTokens", DefaultMaxOutputTokens),
                temperature = 0.4
            }
        }, options: JsonOptions);

        HttpResponseMessage geminiResponse;
        try
        {
            geminiResponse = await httpClient.SendAsync(
                httpRequest,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(ex, "Gemini chat request failed before receiving a response.");
            await WriteSseMessageAsync(
                response,
                "CalAI Coach chưa kết nối được với Gemini. Vui lòng kiểm tra kết nối mạng hoặc cấu hình API.",
                cancellationToken);
            await WriteDoneAsync(response, cancellationToken);
            return;
        }

        using (geminiResponse)
        {
            if (!geminiResponse.IsSuccessStatusCode)
            {
                var detail = await ReadGeminiErrorDetailAsync(geminiResponse, cancellationToken);
                logger.LogWarning(
                    "Gemini chat request returned {StatusCode} ({ReasonPhrase}). Detail: {Detail}",
                    (int)geminiResponse.StatusCode,
                    geminiResponse.ReasonPhrase,
                    detail ?? "<empty>");

                await WriteSseMessageAsync(
                    response,
                    BuildGeminiErrorMessage(geminiResponse, detail),
                    cancellationToken);
                await WriteDoneAsync(response, cancellationToken);
                return;
            }

            var isDoneSent = false;
            var streamedContent = new StringBuilder();
            string? finishReason = null;

            try
            {
                await using var stream = await geminiResponse.Content.ReadAsStreamAsync(cancellationToken);
                using var reader = new StreamReader(stream);

                while (!reader.EndOfStream && !cancellationToken.IsCancellationRequested)
                {
                    var line = await reader.ReadLineAsync(cancellationToken);

                    if (string.IsNullOrWhiteSpace(line) || !line.StartsWith("data: ", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    var payload = line["data: ".Length..];
                    if (payload.Equals("[DONE]", StringComparison.Ordinal))
                    {
                        await WriteFallbackCompletionIfNeededAsync(
                            response,
                            streamedContent,
                            request,
                            finishReason,
                            cancellationToken);
                        await WriteDoneAsync(response, cancellationToken);
                        isDoneSent = true;
                        break;
                    }

                    var result = ExtractGeminiResult(payload);
                    if (!string.IsNullOrWhiteSpace(result.FinishReason))
                    {
                        finishReason = result.FinishReason;
                    }

                    foreach (var content in result.Texts)
                    {
                        streamedContent.Append(content);
                        await WriteSseMessageAsync(response, content, cancellationToken);
                    }

                    if (!string.IsNullOrWhiteSpace(result.FinishReason)
                        && !result.FinishReason.Equals("STOP", StringComparison.OrdinalIgnoreCase))
                    {
                        logger.LogWarning(
                            "Gemini chat stream finished with reason {FinishReason}.",
                            result.FinishReason);

                        var finishMessage = BuildGeminiFinishMessage(result.FinishReason);
                        if (!string.IsNullOrWhiteSpace(finishMessage))
                        {
                            await WriteSseMessageAsync(response, finishMessage, cancellationToken);
                        }

                        await WriteDoneAsync(response, cancellationToken);
                        isDoneSent = true;
                        break;
                    }
                }
            }
            catch (JsonException ex)
            {
                logger.LogWarning(ex, "Gemini chat stream returned an invalid JSON chunk.");
                await WriteSseMessageAsync(
                    response,
                    "\n\n[Phản hồi từ Gemini bị lỗi định dạng giữa chừng, nên câu trả lời có thể chưa đầy đủ.]",
                    cancellationToken);
            }
            catch (IOException ex)
            {
                logger.LogWarning(ex, "Gemini chat stream ended unexpectedly.");
                await WriteSseMessageAsync(
                    response,
                    "\n\n[Kết nối tới Gemini bị ngắt giữa chừng, nên câu trả lời có thể chưa đầy đủ.]",
                    cancellationToken);
            }

            if (!isDoneSent && !cancellationToken.IsCancellationRequested)
            {
                try
                {
                    await WriteFallbackCompletionIfNeededAsync(
                        response,
                        streamedContent,
                        request,
                        finishReason,
                        cancellationToken);
                    await WriteDoneAsync(response, cancellationToken);
                }
                catch (OperationCanceledException)
                {
                }
            }
        }
    }

    private static object[] BuildGeminiContents(ChatRequest request) =>
        request.Messages
            .Where(message => !string.IsNullOrWhiteSpace(message.Content))
            .TakeLast(MaxConversationMessages)
            .Select(message => new
            {
                role = message.Role == CalAI.Core.DTOs.ChatRole.Assistant ? "model" : "user",
                parts = new[]
                {
                    new
                    {
                        text = message.Content
                    }
                }
            })
            .Cast<object>()
            .ToArray();

    private static GeminiStreamResult ExtractGeminiResult(string payload)
    {
        using var document = JsonDocument.Parse(payload);
        if (!document.RootElement.TryGetProperty("candidates", out var candidates))
        {
            return new GeminiStreamResult([], null);
        }

        var texts = new List<string>();
        string? finishReason = null;

        foreach (var candidate in candidates.EnumerateArray())
        {
            if (candidate.TryGetProperty("finishReason", out var finishReasonElement)
                && finishReasonElement.ValueKind == JsonValueKind.String)
            {
                finishReason = finishReasonElement.GetString();
            }

            if (candidate.TryGetProperty("content", out var content)
                && content.TryGetProperty("parts", out var parts))
            {
                foreach (var part in parts.EnumerateArray())
                {
                    if (part.TryGetProperty("text", out var textElement)
                        && textElement.ValueKind == JsonValueKind.String
                        && !string.IsNullOrEmpty(textElement.GetString()))
                    {
                        texts.Add(textElement.GetString()!);
                    }
                }
            }
        }

        return new GeminiStreamResult(texts, finishReason);
    }

    private static string? BuildGeminiFinishMessage(string finishReason) =>
        finishReason.ToUpperInvariant() switch
        {
            "MAX_TOKENS" => "\n\n[Phản hồi bị cắt vì chạm giới hạn token. Hãy thử hỏi ngắn hơn hoặc tăng `Gemini:MaxOutputTokens`.]",
            "SAFETY" => "\n\n[Gemini đã dừng phản hồi vì bộ lọc an toàn.]",
            "RECITATION" => "\n\n[Gemini đã dừng phản hồi vì phát hiện nội dung trích dẫn quá dài.]",
            _ => $"\n\n[Gemini đã dừng phản hồi sớm: {finishReason}.]"
        };

    private sealed record GeminiStreamResult(IReadOnlyList<string> Texts, string? FinishReason);

    private async Task WriteFallbackCompletionIfNeededAsync(
        HttpResponse response,
        StringBuilder streamedContent,
        ChatRequest request,
        string? finishReason,
        CancellationToken cancellationToken)
    {
        var completion = BuildFallbackCompletionIfNeeded(streamedContent.ToString(), request);
        if (string.IsNullOrWhiteSpace(completion))
        {
            return;
        }

        logger.LogWarning(
            "Gemini chat stream ended with an incomplete-looking answer. FinishReason: {FinishReason}. Length: {Length}.",
            finishReason ?? "<none>",
            streamedContent.Length);

        streamedContent.Append(completion);
        await WriteSseMessageAsync(response, completion, cancellationToken);
    }

    private static string? BuildFallbackCompletionIfNeeded(string content, ChatRequest request)
    {
        if (!LooksIncomplete(content))
        {
            return null;
        }

        var lastUserMessage = request.Messages
            .LastOrDefault(message => message.Role == CalAI.Core.DTOs.ChatRole.User)
            ?.Content ?? string.Empty;

        if (IsVietnameseMealRequest(lastUserMessage))
        {
            return " tham khảo một trong các lựa chọn sau:\n\n"
                + "1. Cơm gạo lứt với ức gà áp chảo, rau luộc và một ít dầu ô liu.\n"
                + "2. Cá hồi hoặc cá thu với khoai lang, salad rau xanh và sữa chua không đường.\n"
                + "3. Bún/phở ít nước béo với thịt nạc, nhiều rau, thêm một quả trứng nếu cần đủ năng lượng.\n\n"
                + "Ưu tiên khoảng 30-40g protein, nhiều rau và tinh bột vừa phải để no lâu.";
        }

        return "\n\nMình chưa nhận đủ phần còn lại từ Gemini. Bạn hãy thử gửi lại câu hỏi, hoặc hỏi cụ thể hơn để CalAI trả lời ổn định hơn.";
    }

    private static bool LooksIncomplete(string content)
    {
        var trimmed = content.Trim();
        if (trimmed.Length < 80)
        {
            return true;
        }

        var lower = trimmed.ToLowerInvariant();
        return trimmed.EndsWith(",", StringComparison.Ordinal)
            || trimmed.EndsWith(":", StringComparison.Ordinal)
            || lower.EndsWith(" có thể", StringComparison.Ordinal)
            || lower.EndsWith(" bạn có thể", StringComparison.Ordinal)
            || lower.EndsWith(" nên", StringComparison.Ordinal)
            || lower.EndsWith(" gồm", StringComparison.Ordinal)
            || lower.EndsWith(" như", StringComparison.Ordinal);
    }

    private static bool IsVietnameseMealRequest(string message)
    {
        var lower = message.ToLowerInvariant();
        return lower.Contains("ăn", StringComparison.Ordinal)
            || lower.Contains("bữa", StringComparison.Ordinal)
            || lower.Contains("thực đơn", StringComparison.Ordinal)
            || lower.Contains("calo", StringComparison.Ordinal)
            || lower.Contains("calorie", StringComparison.Ordinal);
    }

    private static string BuildGeminiErrorMessage(
        HttpResponseMessage geminiResponse,
        string? detail)
    {
        if (geminiResponse.StatusCode == HttpStatusCode.TooManyRequests)
        {
            return "Gemini đang giới hạn lượt gọi hoặc tài khoản đã hết quota. Vui lòng đợi một lúc hoặc kiểm tra quota/API key trong Google AI Studio.";
        }

        if (geminiResponse.StatusCode == HttpStatusCode.ServiceUnavailable)
        {
            return "Gemini 2.5 Flash đang quá tải tạm thời. Vui lòng thử lại sau ít phút hoặc đổi sang model Gemini khác nếu lỗi lặp lại.";
        }

        return string.IsNullOrWhiteSpace(detail)
            ? $"Gemini trả về lỗi {(int)geminiResponse.StatusCode}. Vui lòng kiểm tra API key, model và kết nối mạng."
            : $"Gemini trả về lỗi {(int)geminiResponse.StatusCode}: {detail}";
    }

    private static async Task<string?> ReadGeminiErrorDetailAsync(
        HttpResponseMessage geminiResponse,
        CancellationToken cancellationToken)
    {
        var body = await geminiResponse.Content.ReadAsStringAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(body))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(body);
            if (document.RootElement.TryGetProperty("error", out var error)
                && error.TryGetProperty("message", out var message)
                && message.ValueKind == JsonValueKind.String)
            {
                return message.GetString();
            }
        }
        catch (JsonException)
        {
        }

        return body.Length <= 240 ? body : body[..240];
    }

    private static async Task WriteSseMessageAsync(
        HttpResponse response,
        string content,
        CancellationToken cancellationToken)
    {
        await response.WriteAsync($"data: {JsonSerializer.Serialize(content)}\n\n", cancellationToken);
        await response.Body.FlushAsync(cancellationToken);
    }

    private static async Task WriteDoneAsync(HttpResponse response, CancellationToken cancellationToken)
    {
        await response.WriteAsync("data: [DONE]\n\n", cancellationToken);
        await response.Body.FlushAsync(cancellationToken);
    }
}
