using Dapper;
using DAL.Interfaces;
using Model.Entities;

namespace DAL;

public class SessionRepository : ISessionRepository
{
    private readonly IDbConnectionFactory _factory;
    public SessionRepository(IDbConnectionFactory factory) => _factory = factory;

    public async Task AddAsync(PhienDangNhap session)
    {
        using var conn = _factory.Create();
        await conn.ExecuteAsync(
            @"INSERT INTO phien_dang_nhap (ma_nguoi_dung, refresh_token_bam, thiet_bi, dia_chi_ip, tao_luc, het_han_luc)
              VALUES (@MaNguoiDung, @RefreshTokenBam, @ThietBi, @DiaChiIp, @TaoLuc, @HetHanLuc)", session);
    }

    public async Task<PhienDangNhap?> GetByHashAsync(string refreshTokenBam)
    {
        using var conn = _factory.Create();
        return await conn.QueryFirstOrDefaultAsync<PhienDangNhap>(
            "SELECT * FROM phien_dang_nhap WHERE refresh_token_bam = @refreshTokenBam", new { refreshTokenBam });
    }

    public async Task RevokeAsync(long maPhien)
    {
        using var conn = _factory.Create();
        await conn.ExecuteAsync(
            "UPDATE phien_dang_nhap SET thu_hoi_luc = SYSUTCDATETIME() WHERE ma_phien = @maPhien AND thu_hoi_luc IS NULL",
            new { maPhien });
    }

    public async Task RevokeAllAsync(int maNguoiDung)
    {
        using var conn = _factory.Create();
        await conn.ExecuteAsync(
            "UPDATE phien_dang_nhap SET thu_hoi_luc = SYSUTCDATETIME() WHERE ma_nguoi_dung = @maNguoiDung AND thu_hoi_luc IS NULL",
            new { maNguoiDung });
    }
}
