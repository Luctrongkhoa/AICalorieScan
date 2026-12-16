namespace CalAI.Mobile.Services;

public sealed class AccessTokenStore : IAccessTokenStore
{
    public const string AccessTokenKey = "AccessToken";

    public string? AccessToken { get; set; }

    public async Task<string?> GetTokenAsync()
    {
        if (!string.IsNullOrWhiteSpace(AccessToken))
        {
            return AccessToken;
        }

        AccessToken = await SecureStorage.Default.GetAsync(AccessTokenKey);
        return AccessToken;
    }

    public async Task SetTokenAsync(string? token)
    {
        AccessToken = token;

        if (string.IsNullOrWhiteSpace(token))
        {
            SecureStorage.Default.Remove(AccessTokenKey);
            return;
        }

        await SecureStorage.Default.SetAsync(AccessTokenKey, token);
    }

    public void Clear()
    {
        AccessToken = null;
        SecureStorage.Default.Remove(AccessTokenKey);
    }
}
