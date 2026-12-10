using Model;

namespace BLL.Interfaces;

public interface IUserBusiness
{
    Task<PagedResult<UserModel>> SearchAsync(PagingQuery q, string? role);
    Task<UserModel> GetByIdAsync(int id);
    Task<UserModel> CreateAsync(UserCreateModel model);
    Task<UserModel> UpdateAsync(int id, UserUpdateModel model);
    // TODO: xóa tài khoản, đặt lại mật khẩu
}
