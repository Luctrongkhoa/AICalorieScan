using System.Net;
using System.Text;
using System.Text.Json;
using CalAI.Core.DTOs;

namespace CalAI.API.Services;

/// <summary>
/// Analyzes food images with a custom Hugging Face vision model.
/// </summary>
/// <param name="httpClient">The HTTP client.</param>
/// <param name="configuration">The application configuration.</param>
public sealed class FoodScanService(HttpClient httpClient, IConfiguration configuration)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    /// <summary>
    /// Analyzes a food image and returns estimated nutrition data.
    /// </summary>
    /// <param name="request">The food scan request.</param>
    /// <param name="cancellationToken">A token used to cancel the operation.</param>
    /// <returns>The analyzed nutrition estimate.</returns>
    public async Task<FoodScanResponse> AnalyzeAsync(FoodScanRequest request, CancellationToken cancellationToken = default)
    {
        var apiKey = configuration["HuggingFace:ApiKey"];
        var endpointUrl = ResolveEndpointUrl();

        var imageBytes = Convert.FromBase64String(request.Base64ImageData);
        using var response = await SendAnalyzeRequestAsync(endpointUrl, apiKey, request.Base64ImageData, imageBytes, cancellationToken);
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        var estimate = ParseFoodEstimate(document.RootElement);

        return new FoodScanResponse(
            estimate.FoodName,
            estimate.CaloriesPer100g,
            estimate.PortionGrams,
            estimate.TotalCalories,
            estimate.ProteinG,
            estimate.CarbsG,
            estimate.FatG,
            estimate.Confidence);
    }

    private async Task<HttpResponseMessage> SendAnalyzeRequestAsync(
        string endpointUrl,
        string? apiKey,
        string base64Image,
        byte[] imageBytes,
        CancellationToken cancellationToken)
    {
        HttpResponseMessage? lastResponse = null;
        var attempts = new Func<HttpRequestMessage>[]
        {
            () => CreateMultipartImageRequest(endpointUrl, apiKey, imageBytes),
            () => CreateRawImageRequest(endpointUrl, apiKey, imageBytes),
            () => CreateJsonRequest(endpointUrl, apiKey, new { image = base64Image }),
            () => CreateJsonRequest(endpointUrl, apiKey, new { inputs = base64Image }),
            () => CreateJsonRequest(endpointUrl, apiKey, new { data = new[] { $"data:image/jpeg;base64,{base64Image}" } })
        };

        foreach (var createAttempt in attempts)
        {
            using var httpRequest = createAttempt();
            var response = await httpClient.SendAsync(httpRequest, cancellationToken);
            if (response.IsSuccessStatusCode)
            {
                return response;
            }

            if (lastResponse is not null)
            {
                lastResponse.Dispose();
            }

            lastResponse = response;
            if (response.StatusCode != HttpStatusCode.UnprocessableEntity)
            {
                break;
            }
        }

        await ThrowHuggingFaceRequestExceptionAsync(lastResponse!, cancellationToken);
        throw new InvalidOperationException("Unreachable Hugging Face response handling path.");
    }

    private static HttpRequestMessage CreateMultipartImageRequest(string endpointUrl, string? apiKey, byte[] imageBytes)
    {
        var request = CreateRequest(endpointUrl, apiKey);
        var form = new MultipartFormDataContent();
        var imageContent = new ByteArrayContent(imageBytes);
        imageContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/jpeg");
        form.Add(imageContent, "file", "scan.jpg");
        request.Content = form;
        return request;
    }

    private static HttpRequestMessage CreateRawImageRequest(string endpointUrl, string? apiKey, byte[] imageBytes)
    {
        var request = CreateRequest(endpointUrl, apiKey);
        request.Content = new ByteArrayContent(imageBytes);
        request.Content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/jpeg");
        return request;
    }

    private static HttpRequestMessage CreateJsonRequest<T>(string endpointUrl, string? apiKey, T body)
    {
        var request = CreateRequest(endpointUrl, apiKey);
        var json = JsonSerializer.Serialize(body, JsonOptions);
        request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        return request;
    }

    private static HttpRequestMessage CreateRequest(string endpointUrl, string? apiKey)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, endpointUrl);
        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);
        }

        return request;
    }

    private string ResolveEndpointUrl()
    {
        var endpointUrl = configuration["HuggingFace:EndpointUrl"];
        if (!string.IsNullOrWhiteSpace(endpointUrl))
        {
            return endpointUrl;
        }

        var modelId = configuration["HuggingFace:ModelId"];
        if (!string.IsNullOrWhiteSpace(modelId))
        {
            return $"https://api-inference.huggingface.co/models/{modelId}";
        }

        throw new InvalidOperationException("HuggingFace:EndpointUrl or HuggingFace:ModelId must be configured.");
    }

    private static FoodEstimate ParseFoodEstimate(JsonElement root)
    {
        if (root.ValueKind == JsonValueKind.Array && root.GetArrayLength() > 0)
        {
            root = root[0];
        }

        if (root.TryGetProperty("data", out var data)
            && data.ValueKind == JsonValueKind.Array
            && data.GetArrayLength() > 0)
        {
            return ParseFoodEstimate(data[0]);
        }

        if (root.TryGetProperty("generated_text", out var generatedText)
            && generatedText.ValueKind == JsonValueKind.String
            && !string.IsNullOrWhiteSpace(generatedText.GetString()))
        {
            using var generatedDocument = JsonDocument.Parse(ExtractJson(generatedText.GetString()!));
            return ParseFoodEstimate(generatedDocument.RootElement);
        }

        if (root.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(root.GetString()))
        {
            using var generatedDocument = JsonDocument.Parse(ExtractJson(root.GetString()!));
            return ParseFoodEstimate(generatedDocument.RootElement);
        }

        var totalCalories = GetFloat(root, "totalCalories", "calories", "kcal", "caloriesKcal");
        var portionGrams = GetFloat(root, "portionGrams", "estimatedPortionGrams", "servingGrams", "grams", "mass");
        var caloriesPer100g = GetFloat(root, "caloriePer100g", "caloriesPer100g", "kcalPer100g");

        if (caloriesPer100g <= 0 && totalCalories > 0 && portionGrams > 0)
        {
            caloriesPer100g = totalCalories * 100f / portionGrams;
        }

        if (totalCalories <= 0 && caloriesPer100g > 0 && portionGrams > 0)
        {
            totalCalories = caloriesPer100g * portionGrams / 100f;
        }

        if (portionGrams <= 0)
        {
            portionGrams = 100f;
        }

        if (caloriesPer100g <= 0)
        {
            caloriesPer100g = totalCalories;
        }

        return new FoodEstimate(
            GetString(root, "foodName", "food", "label", "name") ?? "Scanned meal",
            caloriesPer100g,
            portionGrams,
            totalCalories,
            GetFloat(root, "proteinG", "protein", "proteinGrams"),
            GetFloat(root, "carbsG", "carbs", "carb", "carbohydrates", "carbohydrateG"),
            GetFloat(root, "fatG", "fat", "fatGrams"),
            0f);
    }

    private static string? GetString(JsonElement root, params string[] propertyNames)
    {
        foreach (var propertyName in propertyNames)
        {
            if (root.TryGetProperty(propertyName, out var value)
                && value.ValueKind == JsonValueKind.String
                && !string.IsNullOrWhiteSpace(value.GetString()))
            {
                return value.GetString();
            }
        }

        return null;
    }

    private static float GetFloat(JsonElement root, params string[] propertyNames)
    {
        foreach (var propertyName in propertyNames)
        {
            if (!root.TryGetProperty(propertyName, out var value))
            {
                continue;
            }

            if (value.ValueKind == JsonValueKind.Number && value.TryGetSingle(out var number))
            {
                return number;
            }

            if (value.ValueKind == JsonValueKind.String
                && float.TryParse(value.GetString(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var parsed))
            {
                return parsed;
            }
        }

        return 0f;
    }

    private static string ExtractJson(string content)
    {
        var start = content.IndexOf('{');
        var end = content.LastIndexOf('}');

        return start >= 0 && end >= start
            ? content[start..(end + 1)]
            : content;
    }

    private static async Task ThrowHuggingFaceRequestExceptionAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        var message = response.StatusCode == HttpStatusCode.TooManyRequests
            ? "The custom food scan model is temporarily rate limited. Please wait a moment and try again."
            : $"The custom food scan model returned {(int)response.StatusCode} ({response.ReasonPhrase}).";

        var content = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!string.IsNullOrWhiteSpace(content))
        {
            try
            {
                using var document = JsonDocument.Parse(content);
                if (document.RootElement.TryGetProperty("error", out var error)
                    && error.ValueKind == JsonValueKind.String
                    && !string.IsNullOrWhiteSpace(error.GetString()))
                {
                    message = error.GetString()!;
                }
            }
            catch (JsonException)
            {
                message = content.Length <= 240 ? content : content[..240];
            }
        }

        throw new HttpRequestException(message, null, response.StatusCode);
    }

    private sealed record FoodEstimate(
        string FoodName,
        float CaloriesPer100g,
        float PortionGrams,
        float TotalCalories,
        float ProteinG,
        float CarbsG,
        float FatG,
        float Confidence);
}
