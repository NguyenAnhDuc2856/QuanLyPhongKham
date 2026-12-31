using System.Data.Common;
using Dapper;
using DAL.Helper;
using DAL.Interfaces;
using Microsoft.Data.SqlClient;
using Model;

namespace DAL;

public class KhamBenhRepository : IKhamBenhRepository
{
    private const string Cols =
        @"lk.ma_luot_kham, lk.ma_lich_hen, lk.ma_benh_nhan, lk.ma_bac_si, lk.ngay_kham, lk.trieu_chung, lk.tien_su_kham,
          lk.nhiet_do, lk.huyet_ap, lk.nhip_tim, lk.can_nang, lk.chieu_cao, lk.chan_doan, lk.ma_icd, lk.ket_luan,
          lk.huong_dieu_tri, lk.ngay_tai_kham, lk.trang_thai, lk.ky_luc, bn.ho_ten AS ten_benh_nhan, nd.ho_ten AS ten_bac_si";
    private const string From =
        @"FROM dbo.luot_kham lk
          INNER JOIN dbo.benh_nhan bn ON bn.ma_benh_nhan = lk.ma_benh_nhan
          INNER JOIN dbo.bac_si bs ON bs.ma_bac_si = lk.ma_bac_si
          INNER JOIN dbo.nguoi_dung nd ON nd.ma_nguoi_dung = bs.ma_nguoi_dung";
    private const string ChiDinhSelect =
        @"SELECT cd.ma_chi_dinh, cd.ma_luot_kham, cd.ma_dich_vu, dv.ten_dich_vu, dv.loai_dich_vu, cd.trang_thai, cd.chi_dinh_luc
          FROM dbo.chi_dinh_can_lam_sang cd INNER JOIN dbo.dich_vu dv ON dv.ma_dich_vu = cd.ma_dich_vu";

    private readonly IDbConnectionFactory _db;
    public KhamBenhRepository(IDbConnectionFactory db) => _db = db;

    public async Task<LuotKhamModel?> GetAsync(int id)
    {
        await using var conn = await _db.OpenAsync();
        return await conn.QuerySingleOrDefaultAsync<LuotKhamModel>($"SELECT {Cols} {From} WHERE lk.ma_luot_kham = @id", new { id });
    }

    public async Task<(List<LuotKhamModel> Items, int Total)> SearchAsync(LuotKhamQuery q, bool chiDaKy)
    {
        // ngay_kham lưu UTC, người dùng lọc theo ngày Việt Nam
        DateTime? tu = q.TuNgay?.ToDateTime(TimeOnly.MinValue).AddHours(-7);
        DateTime? den = q.DenNgay?.ToDateTime(TimeOnly.MinValue).AddDays(1).AddHours(-7);
        const string where = @"WHERE (@maBenhNhan IS NULL OR lk.ma_benh_nhan = @maBenhNhan)
            AND (@maBacSi IS NULL OR lk.ma_bac_si = @maBacSi)
            AND (@tu IS NULL OR lk.ngay_kham >= @tu) AND (@den IS NULL OR lk.ngay_kham < @den)
            AND (@chiDaKy = 0 OR lk.trang_thai = 'DA_KY')";
        var sql = $@"SELECT COUNT(*) {From} {where};
                     SELECT {Cols} {From} {where}
                     ORDER BY lk.ngay_kham {(q.Desc ? "DESC" : "ASC")}, lk.ma_luot_kham
                     OFFSET @skip ROWS FETCH NEXT @take ROWS ONLY;";
        await using var conn = await _db.OpenAsync();
        using var multi = await conn.QueryMultipleAsync(sql,
            new { maBenhNhan = q.MaBenhNhan, maBacSi = q.MaBacSi, tu, den, chiDaKy, skip = q.Skip, take = q.Take });
        var total = await multi.ReadSingleAsync<int>();
        return ((await multi.ReadAsync<LuotKhamModel>()).ToList(), total);
    }

    public async Task<List<LichSuLuotKhamModel>> GetLichSuAsync(int id)
    {
        await using var conn = await _db.OpenAsync();
        return (await conn.QueryAsync<LichSuLuotKhamModel>(
            @"SELECT ls.hanh_dong, ls.ly_do, ls.nguoi_thuc_hien, nd.ho_ten AS ten_nguoi_thuc_hien, ls.thuc_hien_luc
              FROM dbo.lich_su_luot_kham ls INNER JOIN dbo.nguoi_dung nd ON nd.ma_nguoi_dung = ls.nguoi_thuc_hien
              WHERE ls.ma_luot_kham = @id ORDER BY ls.ma_lich_su", new { id })).ToList();
    }

    public async Task<int?> TaoAsync(int maLichHen, LuotKhamSaveModel m, int nguoiLap)
    {
        await using var conn = await _db.OpenAsync();
        await using var tx = await conn.BeginTransactionAsync();
        var rows = await conn.ExecuteAsync(
            @"UPDATE dbo.lich_hen SET trang_thai = 'DANG_KHAM', ngay_cap_nhat = SYSUTCDATETIME()
              WHERE ma_lich_hen = @maLichHen AND trang_thai = 'DA_DEN'", new { maLichHen }, tx);
        if (rows == 0) return null;

        var id = await conn.ExecuteScalarAsync<int>(
            @"INSERT INTO dbo.luot_kham (ma_lich_hen, ma_benh_nhan, ma_bac_si, nguoi_lap)
              OUTPUT INSERTED.ma_luot_kham
              SELECT ma_lich_hen, ma_benh_nhan, ma_bac_si, @nguoiLap FROM dbo.lich_hen WHERE ma_lich_hen = @maLichHen",
            new { maLichHen, nguoiLap }, tx);
        await GhiNoiDungAsync(conn, tx, id, m);
        await LichSuHenAsync(conn, tx, maLichHen, "BAT_DAU_KHAM", "DA_DEN", "DANG_KHAM", nguoiLap);
        await LichSuAsync(conn, tx, id, "TAO", null, null, nguoiLap);
        await tx.CommitAsync();
        return id;
    }

    public Task<KetQuaGhi> CapNhatAsync(int id, LuotKhamSaveModel m)
        => TrongKhoaAsync(id, "MO", async (conn, tx) => { await GhiNoiDungAsync(conn, tx, id, m); return KetQuaGhi.ThanhCong; });

    public Task<KetQuaGhi> HoanThanhAsync(int id, int nguoiKy)
        => TrongKhoaAsync(id, "MO", async (conn, tx) =>
        {
            var cho = await conn.ExecuteScalarAsync<int>(
                @"SELECT COUNT(1) FROM dbo.chi_dinh_can_lam_sang
                  WHERE ma_luot_kham = @id AND trang_thai IN ('DA_CHI_DINH','DANG_THUC_HIEN')", new { id }, tx);
            if (cho > 0) return KetQuaGhi.ConChiDinhCho;

            await conn.ExecuteAsync(
                @"UPDATE dbo.luot_kham SET trang_thai = 'DA_KY', nguoi_ky = @nguoiKy, ky_luc = SYSUTCDATETIME()
                  WHERE ma_luot_kham = @id", new { id, nguoiKy }, tx);
            var maLichHen = await conn.ExecuteScalarAsync<int?>(
                "SELECT ma_lich_hen FROM dbo.luot_kham WHERE ma_luot_kham = @id", new { id }, tx);
            var rows = await conn.ExecuteAsync(
                @"UPDATE dbo.lich_hen SET trang_thai = 'HOAN_THANH', ngay_cap_nhat = SYSUTCDATETIME()
                  WHERE ma_lich_hen = @maLichHen AND trang_thai = 'DANG_KHAM'", new { maLichHen }, tx);
            if (rows > 0) await LichSuHenAsync(conn, tx, maLichHen!.Value, "HOAN_THANH", "DANG_KHAM", "HOAN_THANH", nguoiKy);
            await LichSuAsync(conn, tx, id, "HOAN_THANH", null, null, nguoiKy);
            return KetQuaGhi.ThanhCong;
        });

    public Task<KetQuaGhi> MoLaiAsync(int id, string lyDo, string noiDungTruoc, int nguoi)
        => TrongKhoaAsync(id, "KHOA", async (conn, tx) =>
        {
            await conn.ExecuteAsync(
                @"UPDATE dbo.luot_kham SET trang_thai = 'DA_DIEU_CHINH', nguoi_ky = NULL, ky_luc = NULL
                  WHERE ma_luot_kham = @id", new { id }, tx);
            await LichSuAsync(conn, tx, id, "MO_LAI", lyDo, noiDungTruoc, nguoi);
            return KetQuaGhi.ThanhCong;
        });

    public async Task<List<ChiDinhModel>> GetChiDinhAsync(int maLuotKham)
    {
        await using var conn = await _db.OpenAsync();
        var list = (await conn.QueryAsync<ChiDinhModel>(
            $"{ChiDinhSelect} WHERE cd.ma_luot_kham = @maLuotKham ORDER BY cd.ma_chi_dinh", new { maLuotKham })).ToList();
        var kq = (await conn.QueryAsync<KetQuaModel>(
            @"SELECT k.ma_chi_dinh, k.ten_chi_tieu, k.ket_qua, k.don_vi, k.khoang_tham_chieu, k.bat_thuong, k.tep_dinh_kem
              FROM dbo.ket_qua_can_lam_sang k INNER JOIN dbo.chi_dinh_can_lam_sang cd ON cd.ma_chi_dinh = k.ma_chi_dinh
              WHERE cd.ma_luot_kham = @maLuotKham ORDER BY k.ma_ket_qua", new { maLuotKham })).ToLookup(x => x.MaChiDinh);
        foreach (var cd in list) cd.KetQua = kq[cd.MaChiDinh].ToList();
        return list;
    }

    public async Task<ChiDinhModel?> GetChiDinhByIdAsync(int maChiDinh)
    {
        await using var conn = await _db.OpenAsync();
        return await conn.QuerySingleOrDefaultAsync<ChiDinhModel>($"{ChiDinhSelect} WHERE cd.ma_chi_dinh = @maChiDinh", new { maChiDinh });
    }

    public async Task<(KetQuaGhi Kq, int Id)> ThemChiDinhAsync(int maLuotKham, int maDichVu, int nguoi)
    {
        var id = 0;
        var kq = await TrongKhoaAsync(maLuotKham, "MO", async (conn, tx) =>
        {
            var p = new { maLuotKham, maDichVu, nguoi };
            if (await conn.ExecuteScalarAsync<int>(
                    @"SELECT COUNT(1) FROM dbo.chi_dinh_can_lam_sang
                      WHERE ma_luot_kham = @maLuotKham AND ma_dich_vu = @maDichVu AND trang_thai <> 'DA_HUY'", p, tx) > 0)
                return KetQuaGhi.TrungChiDinh;
            id = await conn.ExecuteScalarAsync<int>(
                @"INSERT INTO dbo.chi_dinh_can_lam_sang (ma_luot_kham, ma_dich_vu, nguoi_chi_dinh)
                  OUTPUT INSERTED.ma_chi_dinh VALUES (@maLuotKham, @maDichVu, @nguoi)", p, tx);
            return KetQuaGhi.ThanhCong;
        });
        return (kq, id);
    }

    public Task<KetQuaGhi> DoiChiDinhAsync(int maLuotKham, int maChiDinh, string tu, string sang)
        => TrongKhoaAsync(maLuotKham, "MO", async (conn, tx) =>
            await conn.ExecuteAsync(
                "UPDATE dbo.chi_dinh_can_lam_sang SET trang_thai = @sang WHERE ma_chi_dinh = @maChiDinh AND trang_thai = @tu",
                new { maChiDinh, tu, sang }, tx) > 0 ? KetQuaGhi.ThanhCong : KetQuaGhi.SaiTrangThai);

    public Task<KetQuaGhi> NhapKetQuaAsync(int maLuotKham, int maChiDinh, string trangThaiCu, List<KetQuaModel> items,
        string? lyDo, string? noiDungTruoc, int nguoi)
        => TrongKhoaAsync(maLuotKham, "MO", async (conn, tx) =>
        {
            var rows = await conn.ExecuteAsync(
                @"UPDATE dbo.chi_dinh_can_lam_sang SET trang_thai = 'DA_CO_KET_QUA'
                  WHERE ma_chi_dinh = @maChiDinh AND trang_thai = @trangThaiCu", new { maChiDinh, trangThaiCu }, tx);
            if (rows == 0) return KetQuaGhi.SaiTrangThai;

            await conn.ExecuteAsync("DELETE FROM dbo.ket_qua_can_lam_sang WHERE ma_chi_dinh = @maChiDinh", new { maChiDinh }, tx);
            foreach (var x in items)
                await conn.ExecuteAsync(
                    @"INSERT INTO dbo.ket_qua_can_lam_sang
                        (ma_chi_dinh, ten_chi_tieu, ket_qua, don_vi, khoang_tham_chieu, bat_thuong, tep_dinh_kem, nguoi_ghi_nhan)
                      VALUES (@maChiDinh, @TenChiTieu, @KetQua, @DonVi, @KhoangThamChieu, @BatThuong, @TepDinhKem, @nguoi)",
                    new { maChiDinh, x.TenChiTieu, x.KetQua, x.DonVi, x.KhoangThamChieu, x.BatThuong, x.TepDinhKem, nguoi }, tx);
            if (noiDungTruoc != null) await LichSuAsync(conn, tx, maLuotKham, "SUA_KET_QUA", lyDo, noiDungTruoc, nguoi);
            return KetQuaGhi.ThanhCong;
        });

    // ---------------- private ----------------
    /// <summary>Khóa dòng lượt khám rồi mới ghi, để không ai sửa được sau khi đã khóa hồ sơ.</summary>
    private async Task<KetQuaGhi> TrongKhoaAsync(int id, string can, Func<SqlConnection, DbTransaction, Task<KetQuaGhi>> work)
    {
        await using var conn = await _db.OpenAsync();
        await using var tx = await conn.BeginTransactionAsync();
        var tt = await conn.QuerySingleOrDefaultAsync<string>(
            "SELECT trang_thai FROM dbo.luot_kham WITH (UPDLOCK, HOLDLOCK) WHERE ma_luot_kham = @id", new { id }, tx);
        if (tt == null) return KetQuaGhi.KhongTimThay;
        if ((tt == "DA_KY") != (can == "KHOA")) return KetQuaGhi.SaiTrangThai;
        var kq = await work(conn, tx);
        if (kq == KetQuaGhi.ThanhCong) await tx.CommitAsync();
        return kq;
    }

    private static Task GhiNoiDungAsync(SqlConnection conn, DbTransaction tx, int id, LuotKhamSaveModel m)
        => conn.ExecuteAsync(
            @"UPDATE dbo.luot_kham SET trieu_chung = @TrieuChung, tien_su_kham = @TienSuKham, nhiet_do = @NhietDo,
                     huyet_ap = @HuyetAp, nhip_tim = @NhipTim, can_nang = @CanNang, chieu_cao = @ChieuCao,
                     chan_doan = @ChanDoan, ma_icd = @MaIcd, ket_luan = @KetLuan, huong_dieu_tri = @HuongDieuTri,
                     ngay_tai_kham = @NgayTaiKham
              WHERE ma_luot_kham = @id",
            new
            {
                id, m.TrieuChung, m.TienSuKham, m.NhietDo, m.HuyetAp, m.NhipTim, m.CanNang, m.ChieuCao,
                m.ChanDoan, m.MaIcd, m.KetLuan, m.HuongDieuTri, m.NgayTaiKham
            }, tx);

    private static Task LichSuAsync(SqlConnection conn, DbTransaction tx, int id, string hanhDong, string? lyDo,
        string? truoc, int nguoi)
        => conn.ExecuteAsync(
            @"INSERT INTO dbo.lich_su_luot_kham (ma_luot_kham, hanh_dong, ly_do, noi_dung_truoc, nguoi_thuc_hien)
              VALUES (@id, @hanhDong, @lyDo, @truoc, @nguoi)", new { id, hanhDong, lyDo, truoc, nguoi }, tx);

    private static Task LichSuHenAsync(SqlConnection conn, DbTransaction tx, int maLichHen, string hanhDong,
        string cu, string moi, int nguoi)
        => conn.ExecuteAsync(
            @"INSERT INTO dbo.lich_su_lich_hen (ma_lich_hen, hanh_dong, trang_thai_cu, trang_thai_moi,
                  ma_bac_si_cu, ma_bac_si_moi, bat_dau_cu, bat_dau_moi, nguoi_thuc_hien)
              SELECT ma_lich_hen, @hanhDong, @cu, @moi, ma_bac_si, ma_bac_si, thoi_gian_bat_dau, thoi_gian_bat_dau, @nguoi
              FROM dbo.lich_hen WHERE ma_lich_hen = @maLichHen", new { maLichHen, hanhDong, cu, moi, nguoi }, tx);
}
