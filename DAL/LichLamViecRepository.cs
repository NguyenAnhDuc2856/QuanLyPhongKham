using Dapper;
using DAL.Helper;
using DAL.Interfaces;
using Model.Entities;

namespace DAL;

public class LichLamViecRepository : ILichLamViecRepository
{
    private readonly IDbConnectionFactory _db;
    public LichLamViecRepository(IDbConnectionFactory db) => _db = db;

    public async Task<List<LichLamViec>> GetByBacSiAsync(int maBacSi)
    {
        await using var conn = await _db.OpenAsync();
        return (await conn.QueryAsync<LichLamViec>(
            @"SELECT ma_lich_lam_viec, ma_bac_si, thu_trong_tuan, gio_bat_dau, gio_ket_thuc, so_phut_moi_luot, dang_hoat_dong
              FROM dbo.lich_lam_viec WHERE ma_bac_si = @maBacSi ORDER BY thu_trong_tuan, gio_bat_dau",
            new { maBacSi })).ToList();
    }

    public async Task<int> AddAsync(LichLamViec x)
    {
        await using var conn = await _db.OpenAsync();
        return await conn.ExecuteScalarAsync<int>(
            @"INSERT INTO dbo.lich_lam_viec (ma_bac_si, thu_trong_tuan, gio_bat_dau, gio_ket_thuc, so_phut_moi_luot, dang_hoat_dong)
              OUTPUT INSERTED.ma_lich_lam_viec
              VALUES (@MaBacSi, @ThuTrongTuan, @GioBatDau, @GioKetThuc, @SoPhutMoiLuot, @DangHoatDong)", x);
    }

    public async Task UpdateAsync(LichLamViec x)
    {
        await using var conn = await _db.OpenAsync();
        await conn.ExecuteAsync(
            @"UPDATE dbo.lich_lam_viec
              SET thu_trong_tuan = @ThuTrongTuan, gio_bat_dau = @GioBatDau, gio_ket_thuc = @GioKetThuc,
                  so_phut_moi_luot = @SoPhutMoiLuot, dang_hoat_dong = @DangHoatDong
              WHERE ma_lich_lam_viec = @MaLichLamViec", x);
    }

    public async Task DeleteAsync(int maLichLamViec)
    {
        await using var conn = await _db.OpenAsync();
        await conn.ExecuteAsync("DELETE FROM dbo.lich_lam_viec WHERE ma_lich_lam_viec = @maLichLamViec", new { maLichLamViec });
    }

    public async Task<List<LichNghiBacSi>> GetNghiAsync(int maBacSi)
    {
        await using var conn = await _db.OpenAsync();
        return (await conn.QueryAsync<LichNghiBacSi>(
            @"SELECT ma_lich_nghi, ma_bac_si, ngay_bat_dau, ngay_ket_thuc, ly_do
              FROM dbo.lich_nghi_bac_si WHERE ma_bac_si = @maBacSi ORDER BY ngay_bat_dau", new { maBacSi })).ToList();
    }

    public async Task<bool> CoNghiAsync(int maBacSi, DateOnly ngay)
    {
        await using var conn = await _db.OpenAsync();
        return await conn.ExecuteScalarAsync<int>(
            @"SELECT COUNT(1) FROM dbo.lich_nghi_bac_si
              WHERE ma_bac_si = @maBacSi AND @ngay BETWEEN ngay_bat_dau AND ngay_ket_thuc",
            new { maBacSi, ngay }) > 0;
    }

    public async Task<int> AddNghiAsync(LichNghiBacSi x)
    {
        await using var conn = await _db.OpenAsync();
        return await conn.ExecuteScalarAsync<int>(
            @"INSERT INTO dbo.lich_nghi_bac_si (ma_bac_si, ngay_bat_dau, ngay_ket_thuc, ly_do)
              OUTPUT INSERTED.ma_lich_nghi
              VALUES (@MaBacSi, @NgayBatDau, @NgayKetThuc, @LyDo)", x);
    }

    public async Task<bool> DeleteNghiAsync(int maBacSi, int maLichNghi)
    {
        await using var conn = await _db.OpenAsync();
        return await conn.ExecuteAsync(
            "DELETE FROM dbo.lich_nghi_bac_si WHERE ma_lich_nghi = @maLichNghi AND ma_bac_si = @maBacSi",
            new { maBacSi, maLichNghi }) > 0;
    }
}
