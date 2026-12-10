using BLL.Exceptions;
using BLL.Helper;
using BLL.Interfaces;
using DAL.Interfaces;
using Model;
using Model.Entities;

namespace BLL;

public class BenhNhanBusiness : IBenhNhanBusiness
{
    private readonly IBenhNhanRepository _repo;
    private readonly IAuditLogBusiness _audit;
    private readonly ICurrentUser _current;

    public BenhNhanBusiness(IBenhNhanRepository repo, IAuditLogBusiness audit, ICurrentUser current)
    {
        _repo = repo;
        _audit = audit;
        _current = current;
    }

    public async Task<PagedResult<BenhNhanModel>> SearchAsync(PagingQuery q)
    {
        var (items, total) = await _repo.SearchAsync(q);
        return new PagedResult<BenhNhanModel>
        {
            Items = items.Select(x => x.ToModel()).ToList(),
            Total = total,
            Page = Math.Max(q.Page, 1),
            PageSize = q.Take
        };
    }

    public async Task<BenhNhanModel> GetByIdAsync(int id)
    {
        var bn = await _repo.GetByIdAsync(id) ?? throw AppException.NotFound("Không tìm thấy bệnh nhân.");

        // Bệnh nhân chỉ được xem hồ sơ của chính mình
        if (IsPatientOnly() && bn.MaNguoiDung != _current.UserId)
            throw AppException.Forbidden("Bạn chỉ được xem hồ sơ của chính mình.");

        await _audit.WriteAsync("VIEW", "BENH_NHAN", id.ToString(), maBenhNhan: id);   // truy cập dữ liệu y tế
        return bn.ToModel();
    }

    public async Task<BenhNhanModel> GetMineAsync()
    {
        var uid = _current.UserId ?? throw AppException.Unauthorized("Chưa đăng nhập.");
        var bn = await _repo.GetByUserIdAsync(uid)
                 ?? throw AppException.NotFound("Tài khoản chưa được liên kết với hồ sơ bệnh nhân.");
        await _audit.WriteAsync("VIEW", "BENH_NHAN", bn.MaBenhNhan.ToString(), maBenhNhan: bn.MaBenhNhan);
        return bn.ToModel();
    }

    // TODO: CreateAsync, UpdateAsync

    // ---------------- private ----------------
    private bool IsPatientOnly()
        => _current.IsInRole(Role.BenhNhan)
           && !_current.Roles.Any(r => r is Role.Admin or Role.LeTan or Role.BacSi or Role.DuocSi);
}
