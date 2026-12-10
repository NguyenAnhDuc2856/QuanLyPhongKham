using Model;
using Model.Entities;

namespace DAL.Interfaces;

public interface IUserRepository
{
    Task<NguoiDung?> GetByIdAsync(int id);
    Task<NguoiDung?> GetByUsernameAsync(string tenDangNhap);
    Task<bool> UsernameExistsAsync(string tenDangNhap);
    Task<bool> EmailExistsAsync(string email, int? excludeId = null);
    Task<(List<NguoiDung> Items, int Total)> SearchAsync(PagingQuery q, string? role);
    Task AddAsync(NguoiDung user);
    Task UpdateAsync(NguoiDung user);
    Task UpdateLoginStateAsync(NguoiDung user);
}
