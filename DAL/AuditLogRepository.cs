using System.Text;
using Dapper;
using DAL.Helper;
using DAL.Interfaces;
using Model;
using Model.Entities;

namespace DAL;

public class AuditLogRepository : IAuditLogRepository
{
    private readonly IDbConnectionFactory _db;
    public AuditLogRepository(IDbConnectionFactory db) => _db = db;

    public async Task AddAsync(NhatKyHoatDong e)
    {
        await using var conn = await _db.OpenAsync();
        e.MaNhatKy = await conn.ExecuteScalarAsync<long>(
            @"INSERT INTO dbo.nhat_ky_hoat_dong
                (ma_nguoi_dung, hanh_dong, doi_tuong, ma_doi_tuong, ma_benh_nhan, du_lieu_truoc, du_lieu_sau,
                 dia_chi_ip, ma_theo_doi, xay_ra_luc)
              OUTPUT INSERTED.ma_nhat_ky
              VALUES (@MaNguoiDung, @HanhDong, @DoiTuong, @MaDoiTuong, @MaBenhNhan, @DuLieuTruoc, @DuLieuSau,
                      @DiaChiIp, @MaTheoDoi, @XayRaLuc)", e);
    }

    public async Task<(List<NhatKyHoatDong> Items, int Total)> SearchAsync(AuditLogQuery q)
    {
        var where = new StringBuilder("WHERE 1 = 1");
        var p = new DynamicParameters();
        if (q.MaNguoiDung.HasValue) { where.Append(" AND ma_nguoi_dung = @MaNguoiDung"); p.Add("MaNguoiDung", q.MaNguoiDung); }
        if (q.MaBenhNhan.HasValue) { where.Append(" AND ma_benh_nhan = @MaBenhNhan"); p.Add("MaBenhNhan", q.MaBenhNhan); }
        if (!string.IsNullOrWhiteSpace(q.HanhDong)) { where.Append(" AND hanh_dong = @HanhDong"); p.Add("HanhDong", q.HanhDong); }
        if (!string.IsNullOrWhiteSpace(q.DoiTuong)) { where.Append(" AND doi_tuong = @DoiTuong"); p.Add("DoiTuong", q.DoiTuong); }
        if (q.TuNgay.HasValue) { where.Append(" AND xay_ra_luc >= @TuNgay"); p.Add("TuNgay", q.TuNgay); }
        if (q.DenNgay.HasValue) { where.Append(" AND xay_ra_luc <= @DenNgay"); p.Add("DenNgay", q.DenNgay); }
        p.Add("skip", q.Skip);
        p.Add("take", q.Take);

        var sql = $@"SELECT COUNT(*) FROM dbo.nhat_ky_hoat_dong {where};
                     SELECT ma_nhat_ky, ma_nguoi_dung, hanh_dong, doi_tuong, ma_doi_tuong, ma_benh_nhan,
                            du_lieu_truoc, du_lieu_sau, dia_chi_ip, ma_theo_doi, xay_ra_luc
                     FROM dbo.nhat_ky_hoat_dong {where}
                     ORDER BY xay_ra_luc DESC, ma_nhat_ky DESC
                     OFFSET @skip ROWS FETCH NEXT @take ROWS ONLY;";

        await using var conn = await _db.OpenAsync();
        using var multi = await conn.QueryMultipleAsync(sql, p);
        var total = await multi.ReadSingleAsync<int>();
        var items = (await multi.ReadAsync<NhatKyHoatDong>()).ToList();
        return (items, total);
    }
}
