namespace CalAI.Mobile.Services;

public sealed class CalAiApiClient(HttpClient httpClient) : ICalAiApiClient
{
    public HttpClient HttpClient { get; } = httpClient;
}
