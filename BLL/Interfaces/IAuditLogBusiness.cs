using Model;

namespace BLL.Interfaces;

public interface IAuditLogBusiness
{
    /// <summary>Ghi nhật ký dùng chung. Gọi SAU khi nghiệp vụ chính đã lưu thành công.</summary>
    Task WriteAsync(string hanhDong, string doiTuong, string? maDoiTuong = null,
        int? maBenhNhan = null, object? truoc = null, object? sau = null, int? maNguoiDung = null);

    Task<PagedResult<AuditLogModel>> SearchAsync(AuditLogQuery q);
}
