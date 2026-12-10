using Dapper;
using DAL.Interfaces;
using Model.Entities;

namespace DAL;

public class AuditLogRepository : IAuditLogRepository
{
    private readonly IDbConnectionFactory _factory;
    public AuditLogRepository(IDbConnectionFactory factory) => _factory = factory;

    public async Task AddAsync(NhatKyHoatDong entry)
    {
        using var conn = _factory.Create();
        await conn.ExecuteAsync(
            @"INSERT INTO nhat_ky_hoat_dong
                (ma_nguoi_dung, hanh_dong, doi_tuong, ma_doi_tuong, ma_benh_nhan,
                 du_lieu_truoc, du_lieu_sau, dia_chi_ip, ma_theo_doi, xay_ra_luc)
              VALUES
                (@MaNguoiDung, @HanhDong, @DoiTuong, @MaDoiTuong, @MaBenhNhan,
                 @DuLieuTruoc, @DuLieuSau, @DiaChiIp, @MaTheoDoi, @XayRaLuc)", entry);
    }
}
