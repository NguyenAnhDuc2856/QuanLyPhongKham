using BLL.Exceptions;
using BLL.Helper;
using BLL.Interfaces;
using DAL.Interfaces;
using Model;

namespace BLL;

public class BacSiBusiness : IBacSiBusiness
{
    private readonly IBacSiRepository _repo;
    private readonly IAuditLogBusiness _audit;

    public BacSiBusiness(IBacSiRepository repo, IAuditLogBusiness audit)
    {
        _repo = repo;
        _audit = audit;
    }

    public async Task<PagedResult<BacSiModel>> SearchAsync(PagingQuery q, string? chuyenKhoa, bool chiDangHoatDong)
    {
        var (items, total) = await _repo.SearchAsync(q, chuyenKhoa, chiDangHoatDong);
        return new PagedResult<BacSiModel>
        {
            Items = items.Select(x => x.ToModel()).ToList(),
            Total = total,
            Page = Math.Max(q.Page, 1),
            PageSize = q.Take
        };
    }

    public async Task<BacSiModel> GetByIdAsync(int id)
    {
        var b = await _repo.GetByIdAsync(id) ?? throw AppException.NotFound("Không tìm thấy bác sĩ.");
        return b.ToModel();
    }

    public async Task<BacSiModel> UpdateAsync(int id, BacSiUpdateModel m)
    {
        var b = await _repo.GetByIdAsync(id) ?? throw AppException.NotFound("Không tìm thấy bác sĩ.");
        var before = b.ToModel();

        b.ChuyenKhoa = m.ChuyenKhoa.Trim();
        b.SoChungChiHanhNghe = TextHelper.Clean(m.SoChungChiHanhNghe);
        b.PhiKham = m.PhiKham;
        b.DangHoatDong = m.DangHoatDong;
        await _repo.UpdateAsync(b);

        var after = b.ToModel();
        await _audit.WriteAsync("UPDATE", "BAC_SI", id.ToString(), truoc: before, sau: after);
        return after;
    }
}
