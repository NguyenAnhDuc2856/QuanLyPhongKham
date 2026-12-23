using Dapper;
using DAL.Helper;
using DAL.Interfaces;
using Model.Entities;

namespace DAL;

public class SessionRepository : ISessionRepository
{
    private readonly IDbConnectionFactory _db;
    private readonly IUserRepository _users;

    public SessionRepository(IDbConnectionFactory db, IUserRepository users)
    {
        _db = db;
        _users = users;
    }

    public async Task AddAsync(PhienDangNhap s)
    {
        await using var conn = await _db.OpenAsync();
        s.MaPhien = await conn.ExecuteScalarAsync<long>(
            @"INSERT INTO dbo.phien_dang_nhap (ma_nguoi_dung, refresh_token_bam, thiet_bi, dia_chi_ip, tao_luc, het_han_luc)
              OUTPUT INSERTED.ma_phien
              VALUES (@MaNguoiDung, @RefreshTokenBam, @ThietBi, @DiaChiIp, @TaoLuc, @HetHanLuc)", s);
    }

    public async Task<PhienDangNhap?> GetByHashAsync(string refreshTokenBam)
    {
        await using var conn = await _db.OpenAsync();
        var s = await conn.QuerySingleOrDefaultAsync<PhienDangNhap>(
            @"SELECT ma_phien, ma_nguoi_dung, refresh_token_bam, thiet_bi, dia_chi_ip, tao_luc, het_han_luc, thu_hoi_luc
              FROM dbo.phien_dang_nhap WHERE refresh_token_bam = @refreshTokenBam", new { refreshTokenBam });
        if (s != null) s.NguoiDung = await _users.GetByIdAsync(s.MaNguoiDung);
        return s;
    }

    public async Task RevokeAsync(long maPhien)
    {
        await using var conn = await _db.OpenAsync();
        await conn.ExecuteAsync(
            "UPDATE dbo.phien_dang_nhap SET thu_hoi_luc = SYSUTCDATETIME() WHERE ma_phien = @maPhien AND thu_hoi_luc IS NULL",
            new { maPhien });
    }

    public async Task RevokeAllAsync(int maNguoiDung)
    {
        await using var conn = await _db.OpenAsync();
        await conn.ExecuteAsync(
            "UPDATE dbo.phien_dang_nhap SET thu_hoi_luc = SYSUTCDATETIME() WHERE ma_nguoi_dung = @maNguoiDung AND thu_hoi_luc IS NULL",
            new { maNguoiDung });
    }
}
