using CalAI.Mobile.Models;

namespace CalAI.Mobile.Services;

public interface IChatApiService
{
    Task<Stream> SendMessageAsync(ChatRequest request, CancellationToken cancellationToken = default);
}
