using System.Text;
using Dapper;
using DAL.Helper;
using DAL.Interfaces;
using Microsoft.Data.SqlClient;
using Model;
using Model.Entities;

namespace DAL;

public class UserRepository : IUserRepository
{
    private static readonly string[] Cols =
    {
        "ma_nguoi_dung", "ten_dang_nhap", "ho_ten", "email", "so_dien_thoai", "mat_khau_bam",
        "dang_hoat_dong", "so_lan_dang_nhap_sai", "khoa_den_luc", "ngay_tao", "ngay_cap_nhat", "da_xoa"
    };
    private static readonly string SelectCols = string.Join(", ", Cols.Select(c => "u." + c));

    private readonly IDbConnectionFactory _db;
    public UserRepository(IDbConnectionFactory db) => _db = db;

    public Task<NguoiDung?> GetByIdAsync(int id)
        => GetOneAsync("u.ma_nguoi_dung = @id", new { id });

    public Task<NguoiDung?> GetByUsernameAsync(string tenDangNhap)
        => GetOneAsync("u.ten_dang_nhap = @tenDangNhap", new { tenDangNhap });

    private async Task<NguoiDung?> GetOneAsync(string where, object param)
    {
        await using var conn = await _db.OpenAsync();
        var u = await conn.QuerySingleOrDefaultAsync<NguoiDung>(
            $"SELECT {SelectCols} FROM dbo.nguoi_dung u WHERE u.da_xoa = 0 AND {where}", param);
        if (u != null) await LoadRelationsAsync(conn, new List<NguoiDung> { u });
        return u;
    }

    // ten_dang_nhap UNIQUE không lọc da_xoa => tính cả tài khoản đã xóa mềm
    public async Task<bool> UsernameExistsAsync(string tenDangNhap)
    {
        await using var conn = await _db.OpenAsync();
        return await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(1) FROM dbo.nguoi_dung WHERE ten_dang_nhap = @tenDangNhap", new { tenDangNhap }) > 0;
    }

    public async Task<bool> EmailExistsAsync(string email, int? excludeId = null)
    {
        await using var conn = await _db.OpenAsync();
        return await conn.ExecuteScalarAsync<int>(
            @"SELECT COUNT(1) FROM dbo.nguoi_dung
              WHERE da_xoa = 0 AND email = @email AND (@excludeId IS NULL OR ma_nguoi_dung <> @excludeId)",
            new { email, excludeId }) > 0;
    }

    public async Task<(List<NguoiDung> Items, int Total)> SearchAsync(PagingQuery q, string? role)
    {
        var where = new StringBuilder("WHERE u.da_xoa = 0");
        var p = new DynamicParameters();

        if (!string.IsNullOrWhiteSpace(q.Keyword))
        {
            where.Append(@" AND (u.ho_ten LIKE @k ESCAPE '\' OR u.ten_dang_nhap LIKE @k ESCAPE '\'
                              OR u.email LIKE @k ESCAPE '\' OR u.so_dien_thoai LIKE @k ESCAPE '\')");
            p.Add("k", SqlHelper.Like(q.Keyword));
        }
        if (!string.IsNullOrWhiteSpace(role))
        {
            where.Append(@" AND EXISTS (SELECT 1 FROM dbo.nguoi_dung_vai_tro r
                                        WHERE r.ma_nguoi_dung = u.ma_nguoi_dung AND r.ma_vai_tro = @role)");
            p.Add("role", role);
        }

        // Chỉ cho sắp xếp theo cột nằm trong danh sách cho phép (chống SQL injection)
        var orderCol = q.SortBy?.ToLowerInvariant() switch
        {
            "hoten" => "u.ho_ten",
            "tendangnhap" => "u.ten_dang_nhap",
            "email" => "u.email",
            _ => "u.ngay_tao"
        };
        var dir = q.Desc ? "DESC" : "ASC";
        p.Add("skip", q.Skip);
        p.Add("take", q.Take);

        var sql = $@"SELECT COUNT(*) FROM dbo.nguoi_dung u {where};
                     SELECT {SelectCols} FROM dbo.nguoi_dung u {where}
                     ORDER BY {orderCol} {dir}, u.ma_nguoi_dung
                     OFFSET @skip ROWS FETCH NEXT @take ROWS ONLY;";

        await using var conn = await _db.OpenAsync();
        using var multi = await conn.QueryMultipleAsync(sql, p);
        var total = await multi.ReadSingleAsync<int>();
        var items = (await multi.ReadAsync<NguoiDung>()).ToList();
        await LoadRelationsAsync(conn, items);
        return (items, total);
    }

    public async Task AddAsync(NguoiDung u)
    {
        await using var conn = await _db.OpenAsync();
        await using var tx = await conn.BeginTransactionAsync();

        u.MaNguoiDung = await conn.ExecuteScalarAsync<int>(
            @"INSERT INTO dbo.nguoi_dung
                (ten_dang_nhap, ho_ten, email, so_dien_thoai, mat_khau_bam, dang_hoat_dong,
                 so_lan_dang_nhap_sai, khoa_den_luc, ngay_tao, da_xoa)
              OUTPUT INSERTED.ma_nguoi_dung
              VALUES (@TenDangNhap, @HoTen, @Email, @SoDienThoai, @MatKhauBam, @DangHoatDong,
                      @SoLanDangNhapSai, @KhoaDenLuc, @NgayTao, 0)", u, tx);

        foreach (var v in u.VaiTros) v.MaNguoiDung = u.MaNguoiDung;
        await InsertRolesAsync(conn, tx, u.VaiTros);
        await UpsertProfilesAsync(conn, tx, u);

        await tx.CommitAsync();
    }

    public async Task UpdateAsync(NguoiDung u, bool syncRoles = false)
    {
        await using var conn = await _db.OpenAsync();
        await using var tx = await conn.BeginTransactionAsync();

        await conn.ExecuteAsync(
            @"UPDATE dbo.nguoi_dung
              SET ho_ten = @HoTen, email = @Email, so_dien_thoai = @SoDienThoai, mat_khau_bam = @MatKhauBam,
                  dang_hoat_dong = @DangHoatDong, so_lan_dang_nhap_sai = @SoLanDangNhapSai,
                  khoa_den_luc = @KhoaDenLuc, ngay_cap_nhat = @NgayCapNhat, da_xoa = @DaXoa
              WHERE ma_nguoi_dung = @MaNguoiDung", u, tx);

        if (syncRoles)
        {
            var want = u.VaiTros.Select(v => v.MaVaiTro).ToList();
            var current = (await conn.QueryAsync<string>(
                "SELECT ma_vai_tro FROM dbo.nguoi_dung_vai_tro WHERE ma_nguoi_dung = @id",
                new { id = u.MaNguoiDung }, tx)).ToList();

            var remove = current.Except(want).ToList();
            if (remove.Count > 0)
                await conn.ExecuteAsync(
                    "DELETE FROM dbo.nguoi_dung_vai_tro WHERE ma_nguoi_dung = @id AND ma_vai_tro IN @remove",
                    new { id = u.MaNguoiDung, remove }, tx);

            var add = u.VaiTros.Where(v => !current.Contains(v.MaVaiTro)).ToList();
            foreach (var v in add) v.MaNguoiDung = u.MaNguoiDung;
            await InsertRolesAsync(conn, tx, add);

            await UpsertProfilesAsync(conn, tx, u);
        }

        await tx.CommitAsync();
    }

    // ---------------- private ----------------
    private static Task InsertRolesAsync(SqlConnection conn, System.Data.Common.DbTransaction tx, IEnumerable<NguoiDungVaiTro> roles)
        => conn.ExecuteAsync(
            "INSERT INTO dbo.nguoi_dung_vai_tro (ma_nguoi_dung, ma_vai_tro, ngay_gan) VALUES (@MaNguoiDung, @MaVaiTro, @NgayGan)",
            roles.Select(r => new { r.MaNguoiDung, r.MaVaiTro, r.NgayGan }).ToList(), tx);

    private static async Task UpsertProfilesAsync(SqlConnection conn, System.Data.Common.DbTransaction tx, NguoiDung u)
    {
        if (u.BacSi != null)
        {
            u.BacSi.MaNguoiDung = u.MaNguoiDung;
            if (u.BacSi.MaBacSi == 0)
                u.BacSi.MaBacSi = await conn.ExecuteScalarAsync<int>(
                    @"INSERT INTO dbo.bac_si (ma_nguoi_dung, chuyen_khoa, so_chung_chi_hanh_nghe, phi_kham, dang_hoat_dong)
                      OUTPUT INSERTED.ma_bac_si
                      VALUES (@MaNguoiDung, @ChuyenKhoa, @SoChungChiHanhNghe, @PhiKham, @DangHoatDong)", u.BacSi, tx);
            else
                await conn.ExecuteAsync(
                    @"UPDATE dbo.bac_si SET chuyen_khoa = @ChuyenKhoa, so_chung_chi_hanh_nghe = @SoChungChiHanhNghe,
                             phi_kham = @PhiKham, dang_hoat_dong = @DangHoatDong
                      WHERE ma_bac_si = @MaBacSi", u.BacSi, tx);
        }

        if (u.DuocSi != null)
        {
            u.DuocSi.MaNguoiDung = u.MaNguoiDung;
            if (u.DuocSi.MaDuocSi == 0)
                u.DuocSi.MaDuocSi = await conn.ExecuteScalarAsync<int>(
                    @"INSERT INTO dbo.duoc_si (ma_nguoi_dung, so_chung_chi_hanh_nghe, dang_hoat_dong)
                      OUTPUT INSERTED.ma_duoc_si
                      VALUES (@MaNguoiDung, @SoChungChiHanhNghe, @DangHoatDong)", u.DuocSi, tx);
            else
                await conn.ExecuteAsync(
                    @"UPDATE dbo.duoc_si SET so_chung_chi_hanh_nghe = @SoChungChiHanhNghe, dang_hoat_dong = @DangHoatDong
                      WHERE ma_duoc_si = @MaDuocSi", u.DuocSi, tx);
        }
    }

    /// <summary>Nạp vai trò + hồ sơ bác sĩ/dược sĩ cho cả danh sách bằng 3 truy vấn (tránh N+1).</summary>
    private static async Task LoadRelationsAsync(SqlConnection conn, List<NguoiDung> users)
    {
        if (users.Count == 0) return;
        var ids = users.Select(x => x.MaNguoiDung).ToList();

        var roles = (await conn.QueryAsync<NguoiDungVaiTro>(
            "SELECT ma_nguoi_dung, ma_vai_tro, ngay_gan FROM dbo.nguoi_dung_vai_tro WHERE ma_nguoi_dung IN @ids", new { ids })).ToList();
        var bacSis = (await conn.QueryAsync<BacSi>(
            @"SELECT ma_bac_si, ma_nguoi_dung, chuyen_khoa, so_chung_chi_hanh_nghe, phi_kham, dang_hoat_dong
              FROM dbo.bac_si WHERE ma_nguoi_dung IN @ids", new { ids })).ToDictionary(x => x.MaNguoiDung);
        var duocSis = (await conn.QueryAsync<DuocSi>(
            @"SELECT ma_duoc_si, ma_nguoi_dung, so_chung_chi_hanh_nghe, dang_hoat_dong
              FROM dbo.duoc_si WHERE ma_nguoi_dung IN @ids", new { ids })).ToDictionary(x => x.MaNguoiDung);

        foreach (var u in users)
        {
            u.VaiTros = roles.Where(r => r.MaNguoiDung == u.MaNguoiDung).ToList();
            u.BacSi = bacSis.GetValueOrDefault(u.MaNguoiDung);
            u.DuocSi = duocSis.GetValueOrDefault(u.MaNguoiDung);
        }
    }
}
