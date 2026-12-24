using Dapper;
using DAL.Helper;
using DAL.Interfaces;
using Model;

namespace DAL;

public class ThongBaoRepository : IThongBaoRepository
{
    private const string SelectCols =
        @"ma_thong_bao, ma_lich_hen, kenh_gui, loai_thong_bao, nguoi_nhan, tieu_de, noi_dung, trang_thai,
          hen_gui_luc, da_gui_luc, so_lan_thu_lai, loi_gan_nhat";

    private readonly IDbConnectionFactory _db;
    public ThongBaoRepository(IDbConnectionFactory db) => _db = db;

    public async Task<int> TaoNhacLichAsync(DateTime tu, DateTime den)
    {
        await using var conn = await _db.OpenAsync();
        return await conn.ExecuteAsync(
            @"INSERT INTO dbo.thong_bao (ma_nguoi_dung, ma_lich_hen, kenh_gui, loai_thong_bao, nguoi_nhan, tieu_de, noi_dung)
              SELECT bn.ma_nguoi_dung, lh.ma_lich_hen, k.kenh, 'NHAC_LICH', k.nguoi_nhan, N'Nhắc lịch khám',
                     CONCAT(N'Phòng khám nhắc ', bn.ho_ten, N': bạn có lịch khám lúc ',
                            FORMAT(lh.thoi_gian_bat_dau, 'HH:mm dd/MM/yyyy'), N' với ', nd.ho_ten, N'.')
              FROM dbo.lich_hen lh
              INNER JOIN dbo.benh_nhan bn ON bn.ma_benh_nhan = lh.ma_benh_nhan
              INNER JOIN dbo.bac_si bs ON bs.ma_bac_si = lh.ma_bac_si
              INNER JOIN dbo.nguoi_dung nd ON nd.ma_nguoi_dung = bs.ma_nguoi_dung
              CROSS APPLY (VALUES ('EMAIL', bn.email), ('SMS', bn.so_dien_thoai)) k(kenh, nguoi_nhan)
              WHERE lh.trang_thai = 'DA_XAC_NHAN'
                AND lh.thoi_gian_bat_dau > @tu AND lh.thoi_gian_bat_dau <= @den
                AND NULLIF(k.nguoi_nhan, '') IS NOT NULL
                AND NOT EXISTS (SELECT 1 FROM dbo.thong_bao t
                                WHERE t.ma_lich_hen = lh.ma_lich_hen AND t.kenh_gui = k.kenh
                                  AND t.loai_thong_bao = 'NHAC_LICH')", new { tu, den });
    }

    public async Task<List<NhacLichModel>> GetCanGuiAsync()
    {
        await using var conn = await _db.OpenAsync();
        return (await conn.QueryAsync<NhacLichModel>(
            $@"SELECT TOP (50) {SelectCols} FROM dbo.thong_bao
               WHERE trang_thai = 'CHO_GUI' AND loai_thong_bao = 'NHAC_LICH' AND hen_gui_luc <= SYSUTCDATETIME()
               ORDER BY hen_gui_luc")).ToList();
    }

    public async Task DanhDauDaGuiAsync(long maThongBao)
    {
        await using var conn = await _db.OpenAsync();
        await conn.ExecuteAsync(
            @"UPDATE dbo.thong_bao SET trang_thai = 'DA_GUI', da_gui_luc = SYSUTCDATETIME(), loi_gan_nhat = NULL
              WHERE ma_thong_bao = @maThongBao AND trang_thai = 'CHO_GUI'", new { maThongBao });
    }

    // Thử tối đa 3 lần, mỗi lần cách nhau 1 phút
    public async Task DanhDauLoiAsync(long maThongBao, string loi)
    {
        await using var conn = await _db.OpenAsync();
        await conn.ExecuteAsync(
            @"UPDATE dbo.thong_bao
              SET so_lan_thu_lai = so_lan_thu_lai + 1, loi_gan_nhat = LEFT(@loi, 500),
                  trang_thai = CASE WHEN so_lan_thu_lai + 1 >= 3 THEN 'THAT_BAI' ELSE 'CHO_GUI' END,
                  hen_gui_luc = DATEADD(MINUTE, 1, SYSUTCDATETIME())
              WHERE ma_thong_bao = @maThongBao AND trang_thai = 'CHO_GUI'", new { maThongBao, loi });
    }

    public async Task<List<NhacLichModel>> GetByLichHenAsync(int maLichHen)
    {
        await using var conn = await _db.OpenAsync();
        return (await conn.QueryAsync<NhacLichModel>(
            $"SELECT {SelectCols} FROM dbo.thong_bao WHERE ma_lich_hen = @maLichHen ORDER BY ma_thong_bao",
            new { maLichHen })).ToList();
    }
}
