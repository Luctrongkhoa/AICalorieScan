using CalAI.Mobile.Models;

namespace CalAI.Mobile.Services;

public interface IUserApiService
{
    Task<UserProfileResponse?> GetProfileAsync(CancellationToken cancellationToken = default);

    Task<UserProfileResponse?> UpdateProfileAsync(UpdateUserProfileRequest request, CancellationToken cancellationToken = default);
}
