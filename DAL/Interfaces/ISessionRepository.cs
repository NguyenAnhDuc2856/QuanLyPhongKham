using Model.Entities;

namespace DAL.Interfaces;

public interface ISessionRepository
{
    Task AddAsync(PhienDangNhap session);
    /// <summary>Trả về phiên kèm NguoiDung (null nếu tài khoản đã bị xóa).</summary>
    Task<PhienDangNhap?> GetByHashAsync(string refreshTokenBam);
    Task RevokeAsync(long maPhien);
    Task RevokeAllAsync(int maNguoiDung);
}
