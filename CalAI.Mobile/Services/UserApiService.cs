using CalAI.Mobile.Models;

namespace CalAI.Mobile.Services;

public sealed class UserApiService(IApiService apiService) : IUserApiService
{
    public Task<UserProfileResponse?> GetProfileAsync(CancellationToken cancellationToken = default) =>
        apiService.GetAsync<UserProfileResponse>("api/user/profile", cancellationToken);

    public Task<UserProfileResponse?> UpdateProfileAsync(UpdateUserProfileRequest request, CancellationToken cancellationToken = default) =>
        apiService.PutAsync<UpdateUserProfileRequest, UserProfileResponse>("api/user/profile", request, cancellationToken);
}
