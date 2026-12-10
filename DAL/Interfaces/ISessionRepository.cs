using Model.Entities;

namespace DAL.Interfaces;

public interface ISessionRepository
{
    Task AddAsync(PhienDangNhap session);
    Task<PhienDangNhap?> GetByHashAsync(string refreshTokenBam);
    Task RevokeAsync(long maPhien);
    Task RevokeAllAsync(int maNguoiDung);
}
