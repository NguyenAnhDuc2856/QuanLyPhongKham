using System.Data;
using Dapper;
using DAL.Interfaces;
using Model;
using Model.Entities;

namespace DAL;

public class UserRepository : IUserRepository
{
    private readonly IDbConnectionFactory _factory;
    public UserRepository(IDbConnectionFactory factory) => _factory = factory;

    public async Task<NguoiDung?> GetByIdAsync(int id)
    {
        using var conn = _factory.Create();
        var user = await conn.QueryFirstOrDefaultAsync<NguoiDung>(
            "SELECT * FROM nguoi_dung WHERE ma_nguoi_dung = @id AND da_xoa = 0", new { id });
        if (user != null) await LoadRelationsAsync(conn, new List<NguoiDung> { user });
        return user;
    }

    public async Task<NguoiDung?> GetByUsernameAsync(string tenDangNhap)
    {
        using var conn = _factory.Create();
        var user = await conn.QueryFirstOrDefaultAsync<NguoiDung>(
            "SELECT * FROM nguoi_dung WHERE ten_dang_nhap = @tenDangNhap AND da_xoa = 0", new { tenDangNhap });
        if (user != null) await LoadRelationsAsync(conn, new List<NguoiDung> { user });
        return user;
    }

    // ten_dang_nhap UNIQUE nên tính cả tài khoản đã xóa mềm
    public async Task<bool> UsernameExistsAsync(string tenDangNhap)
    {
        using var conn = _factory.Create();
        return await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(1) FROM nguoi_dung WHERE ten_dang_nhap = @tenDangNhap", new { tenDangNhap }) > 0;
    }

    public async Task<bool> EmailExistsAsync(string email, int? excludeId = null)
    {
        using var conn = _factory.Create();
        return await conn.ExecuteScalarAsync<int>(
            @"SELECT COUNT(1) FROM nguoi_dung
              WHERE email = @email AND da_xoa = 0 AND (@excludeId IS NULL OR ma_nguoi_dung <> @excludeId)",
            new { email, excludeId }) > 0;
    }

    public async Task<(List<NguoiDung> Items, int Total)> SearchAsync(PagingQuery q, string? role)
    {
        var where = "WHERE u.da_xoa = 0";
        if (!string.IsNullOrWhiteSpace(q.Keyword))
            where += @" AND (u.ho_ten LIKE @keyword OR u.ten_dang_nhap LIKE @keyword
                        OR u.email LIKE @keyword OR u.so_dien_thoai LIKE @keyword)";
        if (!string.IsNullOrWhiteSpace(role))
            where += @" AND EXISTS (SELECT 1 FROM nguoi_dung_vai_tro v
                                    WHERE v.ma_nguoi_dung = u.ma_nguoi_dung AND v.ma_vai_tro = @role)";

        // chỉ cho sắp xếp theo các cột cố định để tránh SQL injection
        var column = q.SortBy?.ToLowerInvariant() switch
        {
            "hoten" => "u.ho_ten",
            "tendangnhap" => "u.ten_dang_nhap",
            "email" => "u.email",
            _ => "u.ngay_tao"
        };
        var direction = q.Desc ? "DESC" : "ASC";

        var param = new { keyword = $"%{q.Keyword?.Trim()}%", role, skip = q.Skip, take = q.Take };

        using var conn = _factory.Create();
        var total = await conn.ExecuteScalarAsync<int>($"SELECT COUNT(1) FROM nguoi_dung u {where}", param);
        var items = (await conn.QueryAsync<NguoiDung>(
            $@"SELECT u.* FROM nguoi_dung u {where}
               ORDER BY {column} {direction}, u.ma_nguoi_dung
               OFFSET @skip ROWS FETCH NEXT @take ROWS ONLY", param)).ToList();

        await LoadRelationsAsync(conn, items);
        return (items, total);
    }

    public async Task AddAsync(NguoiDung user)
    {
        using var conn = _factory.Create();
        await conn.OpenAsync();
        using var tran = conn.BeginTransaction();

        user.MaNguoiDung = await conn.ExecuteScalarAsync<int>(
            @"INSERT INTO nguoi_dung (ten_dang_nhap, ho_ten, email, so_dien_thoai, mat_khau_bam, dang_hoat_dong, ngay_tao)
              OUTPUT INSERTED.ma_nguoi_dung
              VALUES (@TenDangNhap, @HoTen, @Email, @SoDienThoai, @MatKhauBam, @DangHoatDong, @NgayTao)",
            user, tran);

        await SaveRolesAndProfilesAsync(conn, tran, user);
        tran.Commit();
    }

    public async Task UpdateAsync(NguoiDung user)
    {
        using var conn = _factory.Create();
        await conn.OpenAsync();
        using var tran = conn.BeginTransaction();

        await conn.ExecuteAsync(
            @"UPDATE nguoi_dung
              SET ho_ten = @HoTen, email = @Email, so_dien_thoai = @SoDienThoai,
                  dang_hoat_dong = @DangHoatDong, ngay_cap_nhat = @NgayCapNhat
              WHERE ma_nguoi_dung = @MaNguoiDung",
            user, tran);

        await SaveRolesAndProfilesAsync(conn, tran, user);
        tran.Commit();
    }

    public async Task UpdateLoginStateAsync(NguoiDung user)
    {
        using var conn = _factory.Create();
        await conn.ExecuteAsync(
            @"UPDATE nguoi_dung SET so_lan_dang_nhap_sai = @SoLanDangNhapSai, khoa_den_luc = @KhoaDenLuc
              WHERE ma_nguoi_dung = @MaNguoiDung", user);
    }

    // ---------------- private ----------------

    // Lấy vai trò, hồ sơ bác sĩ/dược sĩ cho cả danh sách trong 1 lần (tránh query từng người)
    private static async Task LoadRelationsAsync(IDbConnection conn, List<NguoiDung> users)
    {
        if (users.Count == 0) return;
        var ids = users.Select(x => x.MaNguoiDung).ToArray();

        using var multi = await conn.QueryMultipleAsync(
            @"SELECT * FROM nguoi_dung_vai_tro WHERE ma_nguoi_dung IN @ids;
              SELECT * FROM bac_si WHERE ma_nguoi_dung IN @ids;
              SELECT * FROM duoc_si WHERE ma_nguoi_dung IN @ids;", new { ids });

        var roles = (await multi.ReadAsync<NguoiDungVaiTro>()).ToList();
        var doctors = (await multi.ReadAsync<BacSi>()).ToList();
        var pharmacists = (await multi.ReadAsync<DuocSi>()).ToList();

        foreach (var u in users)
        {
            u.VaiTros = roles.Where(x => x.MaNguoiDung == u.MaNguoiDung).ToList();
            u.BacSi = doctors.FirstOrDefault(x => x.MaNguoiDung == u.MaNguoiDung);
            u.DuocSi = pharmacists.FirstOrDefault(x => x.MaNguoiDung == u.MaNguoiDung);
        }
    }

    private static async Task SaveRolesAndProfilesAsync(IDbConnection conn, IDbTransaction tran, NguoiDung user)
    {
        var id = user.MaNguoiDung;
        var roles = user.VaiTros.Select(x => x.MaVaiTro).ToArray();

        await conn.ExecuteAsync(
            "DELETE FROM nguoi_dung_vai_tro WHERE ma_nguoi_dung = @id AND ma_vai_tro NOT IN @roles",
            new { id, roles }, tran);

        foreach (var role in roles)
        {
            await conn.ExecuteAsync(
                @"IF NOT EXISTS (SELECT 1 FROM nguoi_dung_vai_tro WHERE ma_nguoi_dung = @id AND ma_vai_tro = @role)
                      INSERT INTO nguoi_dung_vai_tro (ma_nguoi_dung, ma_vai_tro) VALUES (@id, @role)",
                new { id, role }, tran);
        }

        if (user.BacSi is { } bs)
        {
            bs.MaNguoiDung = id;
            if (bs.MaBacSi == 0)
                bs.MaBacSi = await conn.ExecuteScalarAsync<int>(
                    @"INSERT INTO bac_si (ma_nguoi_dung, chuyen_khoa, so_chung_chi_hanh_nghe, phi_kham, dang_hoat_dong)
                      OUTPUT INSERTED.ma_bac_si
                      VALUES (@MaNguoiDung, @ChuyenKhoa, @SoChungChiHanhNghe, @PhiKham, @DangHoatDong)",
                    new { bs.MaNguoiDung, bs.ChuyenKhoa, bs.SoChungChiHanhNghe, bs.PhiKham, bs.DangHoatDong }, tran);
            else
                await conn.ExecuteAsync("UPDATE bac_si SET dang_hoat_dong = @DangHoatDong WHERE ma_bac_si = @MaBacSi",
                    new { bs.DangHoatDong, bs.MaBacSi }, tran);
        }

        if (user.DuocSi is { } ds)
        {
            ds.MaNguoiDung = id;
            if (ds.MaDuocSi == 0)
                ds.MaDuocSi = await conn.ExecuteScalarAsync<int>(
                    @"INSERT INTO duoc_si (ma_nguoi_dung, so_chung_chi_hanh_nghe, dang_hoat_dong)
                      OUTPUT INSERTED.ma_duoc_si
                      VALUES (@MaNguoiDung, @SoChungChiHanhNghe, @DangHoatDong)",
                    new { ds.MaNguoiDung, ds.SoChungChiHanhNghe, ds.DangHoatDong }, tran);
            else
                await conn.ExecuteAsync("UPDATE duoc_si SET dang_hoat_dong = @DangHoatDong WHERE ma_duoc_si = @MaDuocSi",
                    new { ds.DangHoatDong, ds.MaDuocSi }, tran);
        }
    }
}
