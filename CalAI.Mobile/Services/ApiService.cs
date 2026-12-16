using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using CalAI.Mobile.ViewModels;
using CalAI.Mobile.Views.Auth;
using CalAI.Mobile.Views.Onboarding;
using Microsoft.Extensions.DependencyInjection;

namespace CalAI.Mobile.Services;

public sealed class ApiService(HttpClient httpClient, IAccessTokenStore tokenStore, IServiceProvider serviceProvider)
    : IApiService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public async Task<T?> GetAsync<T>(string endpoint, CancellationToken cancellationToken = default)
    {
        using var request = await CreateRequestAsync(HttpMethod.Get, endpoint);
        using var response = await httpClient.SendAsync(request, cancellationToken);
        return await ReadResponseAsync<T>(response, cancellationToken);
    }

    public async Task<R?> PostAsync<T, R>(string endpoint, T requestBody, CancellationToken cancellationToken = default)
    {
        using var request = await CreateRequestAsync(HttpMethod.Post, endpoint, requestBody);
        using var response = await httpClient.SendAsync(request, cancellationToken);
        return await ReadResponseAsync<R>(response, cancellationToken);
    }

    public async Task<R?> PutAsync<T, R>(string endpoint, T requestBody, CancellationToken cancellationToken = default)
    {
        using var request = await CreateRequestAsync(HttpMethod.Put, endpoint, requestBody);
        using var response = await httpClient.SendAsync(request, cancellationToken);
        return await ReadResponseAsync<R>(response, cancellationToken);
    }

    public async Task DeleteAsync(string endpoint, CancellationToken cancellationToken = default)
    {
        using var request = await CreateRequestAsync(HttpMethod.Delete, endpoint);
        using var response = await httpClient.SendAsync(request, cancellationToken);
        await EnsureSuccessAsync(response);
    }

    private Task<HttpRequestMessage> CreateRequestAsync(HttpMethod method, string endpoint) =>
        CreateRequestAsync<object>(method, endpoint);

    private async Task<HttpRequestMessage> CreateRequestAsync<T>(
        HttpMethod method,
        string endpoint,
        T? body = default)
    {
        var request = new HttpRequestMessage(method, endpoint);
        var token = await tokenStore.GetTokenAsync();

        if (!string.IsNullOrWhiteSpace(token))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        if (body is not null)
        {
            var json = JsonSerializer.Serialize(body, JsonOptions);
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        }

        return request;
    }

    private async Task<T?> ReadResponseAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        await EnsureSuccessAsync(response);

        if (response.Content.Headers.ContentLength == 0)
        {
            return default;
        }

        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(json))
        {
            return default;
        }

        return JsonSerializer.Deserialize<T>(json, JsonOptions);
    }

    private async Task EnsureSuccessAsync(HttpResponseMessage response)
    {
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            await HandleUnauthorizedAsync();
        }

        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var message = await ReadErrorMessageAsync(response);
        throw new HttpRequestException(message, null, response.StatusCode);
    }

    private static async Task<string> ReadErrorMessageAsync(HttpResponseMessage response)
    {
        var fallback = $"Response status code does not indicate success: {(int)response.StatusCode} ({response.ReasonPhrase}).";
        var content = await response.Content.ReadAsStringAsync();

        if (string.IsNullOrWhiteSpace(content))
        {
            return fallback;
        }

        try
        {
            using var document = JsonDocument.Parse(content);
            if (document.RootElement.TryGetProperty("message", out var message)
                && message.ValueKind == JsonValueKind.String
                && !string.IsNullOrWhiteSpace(message.GetString()))
            {
                return message.GetString()!;
            }
        }
        catch (JsonException)
        {
            return content;
        }

        return fallback;
    }

    private async Task HandleUnauthorizedAsync()
    {
        tokenStore.Clear();
        SecureStorage.Default.Remove(OnboardingViewModel.OnboardingCompleteKey);

        await MainThread.InvokeOnMainThreadAsync(async () =>
        {
            if (Application.Current?.Windows.Count is not > 0)
            {
                return;
            }

            var currentPage = Application.Current.Windows[0].Page;
            if (currentPage is NavigationPage navigationPage
                && navigationPage.CurrentPage is SignInPage)
            {
                return;
            }

            if (currentPage is Shell shell)
            {
                while (shell.Navigation.ModalStack.Count > 0)
                {
                    await shell.Navigation.PopModalAsync(false);
                }
            }

            var signInPage = serviceProvider.GetRequiredService<SignInPage>();
            Application.Current.Windows[0].Page = new NavigationPage(signInPage)
            {
                BarBackgroundColor = Color.FromArgb("#F2F2F7"),
                BarTextColor = Colors.White
            };
        });
    }
}
