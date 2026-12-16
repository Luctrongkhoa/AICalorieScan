namespace CalAI.Mobile.Services;

public interface IAccessTokenStore
{
    string? AccessToken { get; set; }

    Task<string?> GetTokenAsync();

    Task SetTokenAsync(string? token);

    void Clear();
}
