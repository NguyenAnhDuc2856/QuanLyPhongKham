using System.Text;
using Dapper;
using DAL.Helper;
using DAL.Interfaces;
using Model;
using Model.Entities;

namespace DAL;

public class BacSiRepository : IBacSiRepository
{
    private const string SelectJoin =
        @"b.ma_bac_si, b.ma_nguoi_dung, b.chuyen_khoa, b.so_chung_chi_hanh_nghe, b.phi_kham, b.dang_hoat_dong,
          nd.ho_ten, nd.email, nd.so_dien_thoai";
    private const string FromJoin =
        @"FROM dbo.bac_si b INNER JOIN dbo.nguoi_dung nd ON nd.ma_nguoi_dung = b.ma_nguoi_dung AND nd.da_xoa = 0";

    private sealed class Row
    {
        public int MaBacSi { get; set; }
        public int MaNguoiDung { get; set; }
        public string ChuyenKhoa { get; set; } = "";
        public string? SoChungChiHanhNghe { get; set; }
        public decimal PhiKham { get; set; }
        public bool DangHoatDong { get; set; }
        public string HoTen { get; set; } = "";
        public string Email { get; set; } = "";
        public string? SoDienThoai { get; set; }
    }

    private static BacSi Map(Row r) => new()
    {
        MaBacSi = r.MaBacSi, MaNguoiDung = r.MaNguoiDung, ChuyenKhoa = r.ChuyenKhoa,
        SoChungChiHanhNghe = r.SoChungChiHanhNghe, PhiKham = r.PhiKham, DangHoatDong = r.DangHoatDong,
        NguoiDung = new NguoiDung { MaNguoiDung = r.MaNguoiDung, HoTen = r.HoTen, Email = r.Email, SoDienThoai = r.SoDienThoai }
    };

    private readonly IDbConnectionFactory _db;
    public BacSiRepository(IDbConnectionFactory db) => _db = db;

    public async Task<BacSi?> GetByIdAsync(int id)
    {
        await using var conn = await _db.OpenAsync();
        var r = await conn.QuerySingleOrDefaultAsync<Row>(
            $"SELECT {SelectJoin} {FromJoin} WHERE b.ma_bac_si = @id", new { id });
        return r == null ? null : Map(r);
    }

    public async Task<(List<BacSi> Items, int Total)> SearchAsync(PagingQuery q, string? chuyenKhoa, bool chiDangHoatDong)
    {
        var where = new StringBuilder("WHERE 1 = 1");
        var p = new DynamicParameters();
        if (chiDangHoatDong) where.Append(" AND b.dang_hoat_dong = 1");
        if (!string.IsNullOrWhiteSpace(chuyenKhoa))
        {
            where.Append(" AND b.chuyen_khoa = @chuyenKhoa");
            p.Add("chuyenKhoa", chuyenKhoa.Trim());
        }
        if (!string.IsNullOrWhiteSpace(q.Keyword))
        {
            where.Append(@" AND (nd.ho_ten LIKE @k ESCAPE '\' OR b.chuyen_khoa LIKE @k ESCAPE '\')");
            p.Add("k", SqlHelper.Like(q.Keyword));
        }

        var orderCol = q.SortBy?.ToLowerInvariant() switch
        {
            "chuyenkhoa" => "b.chuyen_khoa",
            "phikham" => "b.phi_kham",
            _ => "nd.ho_ten"
        };
        p.Add("skip", q.Skip);
        p.Add("take", q.Take);

        var sql = $@"SELECT COUNT(*) {FromJoin} {where};
                     SELECT {SelectJoin} {FromJoin} {where}
                     ORDER BY {orderCol} {(q.Desc ? "DESC" : "ASC")}, b.ma_bac_si
                     OFFSET @skip ROWS FETCH NEXT @take ROWS ONLY;";

        await using var conn = await _db.OpenAsync();
        using var multi = await conn.QueryMultipleAsync(sql, p);
        var total = await multi.ReadSingleAsync<int>();
        var items = (await multi.ReadAsync<Row>()).Select(Map).ToList();
        return (items, total);
    }

    public async Task UpdateAsync(BacSi b)
    {
        await using var conn = await _db.OpenAsync();
        await conn.ExecuteAsync(
            @"UPDATE dbo.bac_si
              SET chuyen_khoa = @ChuyenKhoa, so_chung_chi_hanh_nghe = @SoChungChiHanhNghe,
                  phi_kham = @PhiKham, dang_hoat_dong = @DangHoatDong
              WHERE ma_bac_si = @MaBacSi", b);
    }
}
