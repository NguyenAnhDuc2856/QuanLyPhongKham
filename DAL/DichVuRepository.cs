using Dapper;
using DAL.Helper;
using DAL.Interfaces;
using Model;

namespace DAL;

public class DichVuRepository : IDichVuRepository
{
    private const string Cols = "ma_dich_vu, ma_so, ten_dich_vu, loai_dich_vu, don_gia, dang_ap_dung";
    private readonly IDbConnectionFactory _db;
    public DichVuRepository(IDbConnectionFactory db) => _db = db;

    public async Task<DichVuModel?> GetAsync(int id)
    {
        await using var conn = await _db.OpenAsync();
        return await conn.QuerySingleOrDefaultAsync<DichVuModel>($"SELECT {Cols} FROM dbo.dich_vu WHERE ma_dich_vu = @id", new { id });
    }

    public async Task<List<DichVuModel>> SearchAsync(string? keyword, string? loai, bool gomNgung)
    {
        await using var conn = await _db.OpenAsync();
        var k = string.IsNullOrWhiteSpace(keyword) ? null : SqlHelper.Like(keyword);
        return (await conn.QueryAsync<DichVuModel>(
            $@"SELECT {Cols} FROM dbo.dich_vu
               WHERE (@gomNgung = 1 OR dang_ap_dung = 1) AND (@loai IS NULL OR loai_dich_vu = @loai)
                 AND (@k IS NULL OR ten_dich_vu LIKE @k ESCAPE '\' OR ma_so LIKE @k ESCAPE '\')
               ORDER BY ma_so", new { gomNgung, loai, k })).ToList();
    }

    public async Task<int> AddAsync(DichVuSaveModel m)
    {
        await using var conn = await _db.OpenAsync();
        return await conn.ExecuteScalarAsync<int>(
            @"INSERT INTO dbo.dich_vu (ma_so, ten_dich_vu, loai_dich_vu, don_gia, dang_ap_dung)
              OUTPUT INSERTED.ma_dich_vu VALUES (@MaSo, @TenDichVu, @LoaiDichVu, @DonGia, @DangApDung)", m);
    }

    public async Task UpdateAsync(int id, DichVuSaveModel m)
    {
        await using var conn = await _db.OpenAsync();
        await conn.ExecuteAsync(
            @"UPDATE dbo.dich_vu SET ma_so = @MaSo, ten_dich_vu = @TenDichVu, loai_dich_vu = @LoaiDichVu,
                     don_gia = @DonGia, dang_ap_dung = @DangApDung WHERE ma_dich_vu = @id",
            new { id, m.MaSo, m.TenDichVu, m.LoaiDichVu, m.DonGia, m.DangApDung });
    }
}
