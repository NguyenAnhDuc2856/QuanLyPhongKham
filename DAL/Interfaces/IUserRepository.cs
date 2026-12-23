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

    /// <summary>Thêm nguoi_dung + vai trò + hồ sơ bác sĩ/dược sĩ (nếu có) trong 1 transaction.</summary>
    Task AddAsync(NguoiDung user);

    /// <summary>Cập nhật nguoi_dung. syncRoles = true: đồng bộ cả vai trò và hồ sơ bác sĩ/dược sĩ theo đối tượng truyền vào.</summary>
    Task UpdateAsync(NguoiDung user, bool syncRoles = false);
}
