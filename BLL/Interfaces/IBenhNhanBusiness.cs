using Model;

namespace BLL.Interfaces;

public interface IBenhNhanBusiness
{
    Task<PagedResult<BenhNhanModel>> SearchAsync(PagingQuery q);
    Task<BenhNhanModel> GetByIdAsync(int id);
    Task<BenhNhanModel> GetMineAsync();
    // TODO: thêm, sửa bệnh nhân
}
