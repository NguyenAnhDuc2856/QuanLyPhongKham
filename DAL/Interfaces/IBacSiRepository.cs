using Model;
using Model.Entities;

namespace DAL.Interfaces;

public interface IBacSiRepository
{
    Task<BacSi?> GetByIdAsync(int id);
    Task<(List<BacSi> Items, int Total)> SearchAsync(PagingQuery q, string? chuyenKhoa, bool chiDangHoatDong);
    Task UpdateAsync(BacSi bacSi);
}
