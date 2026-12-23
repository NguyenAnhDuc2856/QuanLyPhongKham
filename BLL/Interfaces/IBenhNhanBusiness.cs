using Model;

namespace BLL.Interfaces;

public interface IBenhNhanBusiness
{
    Task<PagedResult<BenhNhanModel>> SearchAsync(PagingQuery q);
    Task<BenhNhanModel> GetByIdAsync(int id);
    Task<BenhNhanModel> GetMineAsync();
    Task<BenhNhanModel> CreateAsync(BenhNhanSaveModel model);
    Task<BenhNhanModel> UpdateAsync(int id, BenhNhanSaveModel model);
    Task DeleteAsync(int id);
}
