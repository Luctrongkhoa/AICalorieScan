namespace CalAI.Mobile.Services;

public interface IApiService
{
    Task<T?> GetAsync<T>(string endpoint, CancellationToken cancellationToken = default);

    Task<R?> PostAsync<T, R>(string endpoint, T request, CancellationToken cancellationToken = default);

    Task<R?> PutAsync<T, R>(string endpoint, T request, CancellationToken cancellationToken = default);

    Task DeleteAsync(string endpoint, CancellationToken cancellationToken = default);
}
