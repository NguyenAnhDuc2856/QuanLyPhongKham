using Model;
using Model.Entities;

namespace DAL.Interfaces;

public interface IBenhNhanRepository
{
    Task<BenhNhan?> GetByIdAsync(int id);
    Task<BenhNhan?> GetByUserIdAsync(int maNguoiDung);
    Task<bool> UserLinkedAsync(int maNguoiDung, int? excludeBenhNhanId = null);
    Task<(List<BenhNhan> Items, int Total)> SearchAsync(PagingQuery q);

    /// <summary>Thêm bệnh nhân, tự sinh mã hồ sơ BNxxxxxx. Gán lại MaBenhNhan, MaHoSo, RowVersion.</summary>
    Task AddAsync(BenhNhan benhNhan);

    /// <summary>Cập nhật. expectedRowVersion != null: chỉ cập nhật khi row_version còn khớp. false = không cập nhật được dòng nào.</summary>
    Task<bool> UpdateAsync(BenhNhan benhNhan, byte[]? expectedRowVersion);
}
