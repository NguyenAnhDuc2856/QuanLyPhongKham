using System.Text;
using Dapper;
using DAL.Helper;
using DAL.Interfaces;
using Model;
using Model.Entities;

namespace DAL;

public class BenhNhanRepository : IBenhNhanRepository
{
    private const string SelectCols =
        @"ma_benh_nhan, ma_nguoi_dung, ma_ho_so, ho_ten, ngay_sinh, gioi_tinh, so_dien_thoai, email, dia_chi,
          so_cccd, so_the_bao_hiem, nhom_mau, tien_su_benh, di_ung, benh_man_tinh, ngay_tao, ngay_cap_nhat, da_xoa, row_version";

    private readonly IDbConnectionFactory _db;
    public BenhNhanRepository(IDbConnectionFactory db) => _db = db;

    public async Task<BenhNhan?> GetByIdAsync(int id)
    {
        await using var conn = await _db.OpenAsync();
        return await conn.QuerySingleOrDefaultAsync<BenhNhan>(
            $"SELECT {SelectCols} FROM dbo.benh_nhan WHERE da_xoa = 0 AND ma_benh_nhan = @id", new { id });
    }

    public async Task<BenhNhan?> GetByUserIdAsync(int maNguoiDung)
    {
        await using var conn = await _db.OpenAsync();
        return await conn.QuerySingleOrDefaultAsync<BenhNhan>(
            $"SELECT {SelectCols} FROM dbo.benh_nhan WHERE da_xoa = 0 AND ma_nguoi_dung = @maNguoiDung", new { maNguoiDung });
    }

    // ux_benh_nhan_nguoi_dung không lọc da_xoa => tính cả hồ sơ đã xóa mềm
    public async Task<bool> UserLinkedAsync(int maNguoiDung, int? excludeBenhNhanId = null)
    {
        await using var conn = await _db.OpenAsync();
        return await conn.ExecuteScalarAsync<int>(
            @"SELECT COUNT(1) FROM dbo.benh_nhan
              WHERE ma_nguoi_dung = @maNguoiDung AND (@excludeBenhNhanId IS NULL OR ma_benh_nhan <> @excludeBenhNhanId)",
            new { maNguoiDung, excludeBenhNhanId }) > 0;
    }

    public async Task<(List<BenhNhan> Items, int Total)> SearchAsync(PagingQuery q)
    {
        var where = new StringBuilder("WHERE da_xoa = 0");
        var p = new DynamicParameters();
        if (!string.IsNullOrWhiteSpace(q.Keyword))
        {
            where.Append(@" AND (ho_ten LIKE @k ESCAPE '\' OR ma_ho_so LIKE @k ESCAPE '\'
                              OR so_dien_thoai LIKE @k ESCAPE '\' OR so_cccd LIKE @k ESCAPE '\' OR email LIKE @k ESCAPE '\')");
            p.Add("k", SqlHelper.Like(q.Keyword));
        }

        var orderCol = q.SortBy?.ToLowerInvariant() switch
        {
            "hoten" => "ho_ten",
            "ngaysinh" => "ngay_sinh",
            _ => "ngay_tao"
        };
        p.Add("skip", q.Skip);
        p.Add("take", q.Take);

        var sql = $@"SELECT COUNT(*) FROM dbo.benh_nhan {where};
                     SELECT {SelectCols} FROM dbo.benh_nhan {where}
                     ORDER BY {orderCol} {(q.Desc ? "DESC" : "ASC")}, ma_benh_nhan
                     OFFSET @skip ROWS FETCH NEXT @take ROWS ONLY;";

        await using var conn = await _db.OpenAsync();
        using var multi = await conn.QueryMultipleAsync(sql, p);
        var total = await multi.ReadSingleAsync<int>();
        var items = (await multi.ReadAsync<BenhNhan>()).ToList();
        return (items, total);
    }

    public async Task AddAsync(BenhNhan bn)
    {
        await using var conn = await _db.OpenAsync();
        await using var tx = await conn.BeginTransactionAsync();

        // ma_ho_so NOT NULL + UNIQUE: chèn mã tạm, có IDENTITY rồi đổi thành BN000123 trong cùng transaction
        bn.MaHoSo = "TMP" + Guid.NewGuid().ToString("N")[..16];
        bn.MaBenhNhan = await conn.ExecuteScalarAsync<int>(
            @"INSERT INTO dbo.benh_nhan
                (ma_nguoi_dung, ma_ho_so, ho_ten, ngay_sinh, gioi_tinh, so_dien_thoai, email, dia_chi, so_cccd,
                 so_the_bao_hiem, nhom_mau, tien_su_benh, di_ung, benh_man_tinh, ngay_tao, da_xoa)
              OUTPUT INSERTED.ma_benh_nhan
              VALUES (@MaNguoiDung, @MaHoSo, @HoTen, @NgaySinh, @GioiTinh, @SoDienThoai, @Email, @DiaChi, @SoCccd,
                      @SoTheBaoHiem, @NhomMau, @TienSuBenh, @DiUng, @BenhManTinh, @NgayTao, 0)", bn, tx);

        bn.MaHoSo = $"BN{bn.MaBenhNhan:D6}";
        bn.RowVersion = await conn.ExecuteScalarAsync<byte[]>(
            @"UPDATE dbo.benh_nhan SET ma_ho_so = @MaHoSo WHERE ma_benh_nhan = @MaBenhNhan;
              SELECT row_version FROM dbo.benh_nhan WHERE ma_benh_nhan = @MaBenhNhan;", bn, tx) ?? Array.Empty<byte>();

        await tx.CommitAsync();
    }

    public async Task<bool> UpdateAsync(BenhNhan bn, byte[]? expectedRowVersion)
    {
        var sql = @"UPDATE dbo.benh_nhan
                    SET ma_nguoi_dung = @MaNguoiDung, ho_ten = @HoTen, ngay_sinh = @NgaySinh, gioi_tinh = @GioiTinh,
                        so_dien_thoai = @SoDienThoai, email = @Email, dia_chi = @DiaChi, so_cccd = @SoCccd,
                        so_the_bao_hiem = @SoTheBaoHiem, nhom_mau = @NhomMau, tien_su_benh = @TienSuBenh,
                        di_ung = @DiUng, benh_man_tinh = @BenhManTinh, ngay_cap_nhat = @NgayCapNhat, da_xoa = @DaXoa
                    WHERE ma_benh_nhan = @MaBenhNhan AND da_xoa = 0";
        var p = new DynamicParameters(bn);
        if (expectedRowVersion != null)
        {
            sql += " AND row_version = @Expected";      // optimistic concurrency
            p.Add("Expected", expectedRowVersion, System.Data.DbType.Binary);
        }

        await using var conn = await _db.OpenAsync();
        var rows = await conn.ExecuteAsync(sql, p);
        if (rows == 0) return false;

        bn.RowVersion = await conn.ExecuteScalarAsync<byte[]>(
            "SELECT row_version FROM dbo.benh_nhan WHERE ma_benh_nhan = @MaBenhNhan", new { bn.MaBenhNhan }) ?? bn.RowVersion;
        return true;
    }
}
