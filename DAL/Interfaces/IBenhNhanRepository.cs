using Model;
using Model.Entities;

namespace DAL.Interfaces;

public interface IBenhNhanRepository
{
    Task<BenhNhan?> GetByIdAsync(int id);
    Task<BenhNhan?> GetByUserIdAsync(int maNguoiDung);
    Task<(List<BenhNhan> Items, int Total)> SearchAsync(PagingQuery q);
    // TODO: thêm, sửa bệnh nhân
}
