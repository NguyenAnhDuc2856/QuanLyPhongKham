using Model;

namespace BLL.Interfaces;

public interface IAuthBusiness
{
    Task<AuthenticateModel> LoginAsync(LoginModel model);
    Task<AuthenticateModel> RefreshAsync(string refreshToken);
    Task LogoutAsync(string refreshToken);
    Task<UserModel> GetMeAsync();
    Task ChangePasswordAsync(ChangePasswordModel model);
}
