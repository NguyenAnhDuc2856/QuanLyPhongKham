using System.Data;
using System.Data.Common;
using System.Text;
using Dapper;
using DAL.Helper;
using DAL.Interfaces;
using Microsoft.Data.SqlClient;
using Model;
using Model.Entities;

namespace DAL;

public class LichHenRepository : ILichHenRepository
{
    private const string SelectCols =
        @"lh.ma_lich_hen, lh.ma_benh_nhan, lh.ma_bac_si, lh.thoi_gian_bat_dau, lh.thoi_gian_ket_thuc, lh.trang_thai,
          lh.ly_do_kham, lh.kenh_dat, lh.ly_do_huy, lh.nguoi_tao, lh.nguoi_xac_nhan, lh.ngay_tao, lh.ngay_cap_nhat,
          bn.ho_ten AS ten_benh_nhan, nd.ho_ten AS ten_bac_si";
    private const string FromJoin =
        @"FROM dbo.lich_hen lh
          INNER JOIN dbo.benh_nhan bn ON bn.ma_benh_nhan = lh.ma_benh_nhan
          INNER JOIN dbo.bac_si bs ON bs.ma_bac_si = lh.ma_bac_si
          INNER JOIN dbo.nguoi_dung nd ON nd.ma_nguoi_dung = bs.ma_nguoi_dung";

    private readonly IDbConnectionFactory _db;
    public LichHenRepository(IDbConnectionFactory db) => _db = db;

    public async Task<LichHen?> GetByIdAsync(int id)
    {
        await using var conn = await _db.OpenAsync();
        return await conn.QuerySingleOrDefaultAsync<LichHen>(
            $"SELECT {SelectCols} {FromJoin} WHERE lh.ma_lich_hen = @id", new { id });
    }

    public async Task<(List<LichHen> Items, int Total)> SearchAsync(LichHenQuery q)
    {
        var where = new StringBuilder("WHERE 1 = 1");
        var p = new DynamicParameters();
        if (q.MaBacSi.HasValue) { where.Append(" AND lh.ma_bac_si = @maBacSi"); p.Add("maBacSi", q.MaBacSi); }
        if (q.MaBenhNhan.HasValue) { where.Append(" AND lh.ma_benh_nhan = @maBenhNhan"); p.Add("maBenhNhan", q.MaBenhNhan); }
        if (!string.IsNullOrWhiteSpace(q.TrangThai)) { where.Append(" AND lh.trang_thai = @trangThai"); p.Add("trangThai", q.TrangThai); }
        if (q.TuNgay is { } tu) { where.Append(" AND lh.thoi_gian_bat_dau >= @tu"); p.Add("tu", tu.ToDateTime(TimeOnly.MinValue)); }
        if (q.DenNgay is { } den) { where.Append(" AND lh.thoi_gian_bat_dau < @den"); p.Add("den", den.AddDays(1).ToDateTime(TimeOnly.MinValue)); }
        if (!string.IsNullOrWhiteSpace(q.Keyword))
        {
            where.Append(@" AND (bn.ho_ten LIKE @k ESCAPE '\' OR bn.ma_ho_so LIKE @k ESCAPE '\'
                              OR bn.so_dien_thoai LIKE @k ESCAPE '\' OR nd.ho_ten LIKE @k ESCAPE '\')");
            p.Add("k", SqlHelper.Like(q.Keyword));
        }

        var orderCol = q.SortBy?.ToLowerInvariant() switch
        {
            "ngaytao" => "lh.ngay_tao",
            "trangthai" => "lh.trang_thai",
            _ => "lh.thoi_gian_bat_dau"
        };
        p.Add("skip", q.Skip);
        p.Add("take", q.Take);

        var sql = $@"SELECT COUNT(*) {FromJoin} {where};
                     SELECT {SelectCols} {FromJoin} {where}
                     ORDER BY {orderCol} {(q.Desc ? "DESC" : "ASC")}, lh.ma_lich_hen
                     OFFSET @skip ROWS FETCH NEXT @take ROWS ONLY;";

        await using var conn = await _db.OpenAsync();
        using var multi = await conn.QueryMultipleAsync(sql, p);
        var total = await multi.ReadSingleAsync<int>();
        return ((await multi.ReadAsync<LichHen>()).ToList(), total);
    }

    public async Task<int?> GetMaBacSiByUserAsync(int maNguoiDung)
    {
        await using var conn = await _db.OpenAsync();
        return await conn.QuerySingleOrDefaultAsync<int?>(
            "SELECT ma_bac_si FROM dbo.bac_si WHERE ma_nguoi_dung = @maNguoiDung", new { maNguoiDung });
    }

    public async Task<List<LichHen>> GetBanAsync(int maBacSi, DateTime tu, DateTime den)
    {
        await using var conn = await _db.OpenAsync();
        return (await conn.QueryAsync<LichHen>(
            $@"SELECT {SelectCols} {FromJoin}
               WHERE lh.ma_bac_si = @maBacSi AND lh.trang_thai <> 'DA_HUY'
                 AND lh.thoi_gian_bat_dau < @den AND lh.thoi_gian_ket_thuc > @tu",
            new { maBacSi, tu, den })).ToList();
    }

    public async Task<List<LichHen>> GetSapToiAsync(int maBacSi, DateTime tu)
    {
        await using var conn = await _db.OpenAsync();
        return (await conn.QueryAsync<LichHen>(
            $@"SELECT {SelectCols} {FromJoin}
               WHERE lh.ma_bac_si = @maBacSi AND lh.trang_thai IN ('CHO_XAC_NHAN','DA_XAC_NHAN')
                 AND lh.thoi_gian_bat_dau >= @tu",
            new { maBacSi, tu })).ToList();
    }

    // Stored procedure có sẵn: khóa lịch bác sĩ + bệnh nhân rồi mới kiểm tra trùng
    public async Task<int> TaoAsync(LichHen x)
    {
        await using var conn = await _db.OpenAsync();
        return await conn.QuerySingleAsync<int>("dbo.sp_tao_lich_hen", new
        {
            ma_benh_nhan = x.MaBenhNhan,
            ma_bac_si = x.MaBacSi,
            thoi_gian_bat_dau = x.ThoiGianBatDau,
            thoi_gian_ket_thuc = x.ThoiGianKetThuc,
            nguoi_tao = x.NguoiTao,
            ly_do_kham = x.LyDoKham,
            kenh_dat = x.KenhDat
        }, commandType: CommandType.StoredProcedure);
    }

    public async Task<KetQuaDoiLich> DoiLichAsync(LichHen cu, int maBacSi, DateTime batDau, DateTime ketThuc,
        string? lyDo, int nguoiThucHien)
    {
        await using var conn = await _db.OpenAsync();
        await using var tx = await conn.BeginTransactionAsync();   // không Commit => tự rollback

        // Cùng tên khóa và cùng thứ tự với sp_tao_lich_hen để hai thao tác chặn được nhau
        if (!await KhoaAsync(conn, tx, $"lichhen_bacsi_{maBacSi}")
            || !await KhoaAsync(conn, tx, $"lichhen_benhnhan_{cu.MaBenhNhan}"))
            return KetQuaDoiLich.KhongKhoaDuoc;

        const string trung = @"SELECT COUNT(1) FROM dbo.lich_hen
            WHERE ma_lich_hen <> @id AND trang_thai <> 'DA_HUY'
              AND thoi_gian_bat_dau < @ketThuc AND thoi_gian_ket_thuc > @batDau AND ";
        var p = new
        {
            id = cu.MaLichHen, maBacSi, maBenhNhan = cu.MaBenhNhan, batDau, ketThuc,
            trangThaiCu = cu.TrangThai, batDauCu = cu.ThoiGianBatDau, bacSiCu = cu.MaBacSi, lyDo, nguoiThucHien
        };
        if (await conn.ExecuteScalarAsync<int>(trung + "ma_bac_si = @maBacSi", p, tx) > 0) return KetQuaDoiLich.TrungBacSi;
        if (await conn.ExecuteScalarAsync<int>(trung + "ma_benh_nhan = @maBenhNhan", p, tx) > 0) return KetQuaDoiLich.TrungBenhNhan;

        // Đổi lịch xong quay về chờ xác nhận
        var rows = await conn.ExecuteAsync(
            @"UPDATE dbo.lich_hen
              SET ma_bac_si = @maBacSi, thoi_gian_bat_dau = @batDau, thoi_gian_ket_thuc = @ketThuc,
                  trang_thai = 'CHO_XAC_NHAN', nguoi_xac_nhan = NULL, ngay_cap_nhat = SYSUTCDATETIME()
              WHERE ma_lich_hen = @id AND trang_thai = @trangThaiCu AND thoi_gian_bat_dau = @batDauCu
                AND ma_bac_si = @bacSiCu", p, tx);
        if (rows == 0) return KetQuaDoiLich.TrangThaiDaDoi;

        await conn.ExecuteAsync(
            @"INSERT INTO dbo.lich_su_lich_hen (ma_lich_hen, hanh_dong, trang_thai_cu, trang_thai_moi,
                  ma_bac_si_cu, ma_bac_si_moi, bat_dau_cu, bat_dau_moi, ly_do, nguoi_thuc_hien)
              VALUES (@id, 'DOI_LICH', @trangThaiCu, 'CHO_XAC_NHAN', @bacSiCu, @maBacSi, @batDauCu, @batDau, @lyDo, @nguoiThucHien)",
            p, tx);
        await HuyNhacAsync(conn, tx, cu.MaLichHen, "Lịch hẹn đã đổi.");

        await tx.CommitAsync();
        return KetQuaDoiLich.ThanhCong;
    }

    public async Task<bool> ChuyenTrangThaiAsync(LichHen cu, string trangThaiMoi, string hanhDong, string? lyDo, int nguoiThucHien)
    {
        await using var conn = await _db.OpenAsync();
        await using var tx = await conn.BeginTransactionAsync();
        var p = new
        {
            id = cu.MaLichHen, trangThaiCu = cu.TrangThai, trangThaiMoi, hanhDong, lyDo, nguoiThucHien,
            batDau = cu.ThoiGianBatDau, maBacSi = cu.MaBacSi
        };

        var rows = await conn.ExecuteAsync(
            @"UPDATE dbo.lich_hen
              SET trang_thai = @trangThaiMoi, ngay_cap_nhat = SYSUTCDATETIME(),
                  ly_do_huy = CASE WHEN @trangThaiMoi = 'DA_HUY' THEN @lyDo ELSE ly_do_huy END,
                  nguoi_xac_nhan = CASE WHEN @trangThaiMoi = 'DA_XAC_NHAN' THEN @nguoiThucHien ELSE nguoi_xac_nhan END
              WHERE ma_lich_hen = @id AND trang_thai = @trangThaiCu AND thoi_gian_bat_dau = @batDau", p, tx);
        if (rows == 0) return false;

        await conn.ExecuteAsync(
            @"INSERT INTO dbo.lich_su_lich_hen (ma_lich_hen, hanh_dong, trang_thai_cu, trang_thai_moi,
                  ma_bac_si_cu, ma_bac_si_moi, bat_dau_cu, bat_dau_moi, ly_do, nguoi_thuc_hien)
              VALUES (@id, @hanhDong, @trangThaiCu, @trangThaiMoi, @maBacSi, @maBacSi, @batDau, @batDau, @lyDo, @nguoiThucHien)",
            p, tx);
        if (trangThaiMoi is TrangThaiLichHen.DaHuy) await HuyNhacAsync(conn, tx, cu.MaLichHen, "Lịch hẹn đã hủy.");

        await tx.CommitAsync();
        return true;
    }

    public async Task<List<LichSuLichHenModel>> GetLichSuAsync(int maLichHen)
    {
        await using var conn = await _db.OpenAsync();
        return (await conn.QueryAsync<LichSuLichHenModel>(
            @"SELECT ls.ma_lich_su, ls.hanh_dong, ls.trang_thai_cu, ls.trang_thai_moi, ls.ma_bac_si_cu, ls.ma_bac_si_moi,
                     ls.bat_dau_cu, ls.bat_dau_moi, ls.ly_do, ls.nguoi_thuc_hien, nd.ho_ten AS ten_nguoi_thuc_hien,
                     ls.thuc_hien_luc
              FROM dbo.lich_su_lich_hen ls
              INNER JOIN dbo.nguoi_dung nd ON nd.ma_nguoi_dung = ls.nguoi_thuc_hien
              WHERE ls.ma_lich_hen = @maLichHen ORDER BY ls.ma_lich_su", new { maLichHen })).ToList();
    }

    private static async Task<bool> KhoaAsync(SqlConnection conn, DbTransaction tx, string resource)
        => await conn.ExecuteScalarAsync<int>(
            @"DECLARE @r INT;
              EXEC @r = sys.sp_getapplock @Resource = @resource, @LockMode = 'Exclusive',
                                          @LockOwner = 'Transaction', @LockTimeout = 10000;
              SELECT @r;", new { resource }, tx) >= 0;

    // Đổi loại để giữ lại lịch sử nhắc và cho phép tạo nhắc mới (ux_tb_nhac_lich chỉ áp dụng NHAC_LICH)
    private static Task HuyNhacAsync(SqlConnection conn, DbTransaction tx, int maLichHen, string lyDo)
        => conn.ExecuteAsync(
            @"UPDATE dbo.thong_bao
              SET loai_thong_bao = 'NHAC_LICH_CU',
                  loi_gan_nhat = CASE WHEN trang_thai = 'CHO_GUI' THEN @lyDo ELSE loi_gan_nhat END,
                  trang_thai = CASE WHEN trang_thai = 'CHO_GUI' THEN 'THAT_BAI' ELSE trang_thai END
              WHERE ma_lich_hen = @maLichHen AND loai_thong_bao = 'NHAC_LICH'", new { maLichHen, lyDo }, tx);
}
