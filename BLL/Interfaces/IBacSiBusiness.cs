using Model;

namespace BLL.Interfaces;

public interface IBacSiBusiness
{
    Task<PagedResult<BacSiModel>> SearchAsync(PagingQuery q, string? chuyenKhoa, bool chiDangHoatDong);
    Task<BacSiModel> GetByIdAsync(int id);
    Task<BacSiModel> UpdateAsync(int id, BacSiUpdateModel model);
}
