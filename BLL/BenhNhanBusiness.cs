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
    private readonly IUserRepository _users;
    private readonly IAuditLogBusiness _audit;
    private readonly ICurrentUser _current;

    public BenhNhanBusiness(IBenhNhanRepository repo, IUserRepository users, IAuditLogBusiness audit, ICurrentUser current)
    {
        _repo = repo;
        _users = users;
        _audit = audit;
        _current = current;
    }

    public async Task<PagedResult<BenhNhanModel>> SearchAsync(PagingQuery q)
    {
        var (items, total) = await _repo.SearchAsync(q);
        return new PagedResult<BenhNhanModel>
        {
            Items = items.Select(x => Che(x.ToModel())).ToList(),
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
        return Che(bn.ToModel());
    }

    public async Task<BenhNhanModel> GetMineAsync()
    {
        var uid = _current.UserId ?? throw AppException.Unauthorized("Chưa đăng nhập.");
        var bn = await _repo.GetByUserIdAsync(uid)
                 ?? throw AppException.NotFound("Tài khoản chưa được liên kết với hồ sơ bệnh nhân.");
        await _audit.WriteAsync("VIEW", "BENH_NHAN", bn.MaBenhNhan.ToString(), maBenhNhan: bn.MaBenhNhan);
        return bn.ToModel();
    }

    public async Task<BenhNhanModel> CreateAsync(BenhNhanSaveModel m)
    {
        ValidateBusiness(m);
        if (m.MaNguoiDung.HasValue) await ValidateLinkAsync(m.MaNguoiDung.Value, null);

        var bn = new BenhNhan();
        ApplyTo(bn, m);
        await _repo.AddAsync(bn);

        var result = bn.ToModel();
        await _audit.WriteAsync("CREATE", "BENH_NHAN", bn.MaBenhNhan.ToString(), bn.MaBenhNhan, sau: An(bn.ToModel()));
        return Che(result);
    }

    public async Task<BenhNhanModel> UpdateAsync(int id, BenhNhanSaveModel m)
    {
        ValidateBusiness(m);
        var bn = await _repo.GetByIdAsync(id) ?? throw AppException.NotFound("Không tìm thấy bệnh nhân.");
        var before = bn.ToModel();

        if (m.MaNguoiDung.HasValue && m.MaNguoiDung != bn.MaNguoiDung)
            await ValidateLinkAsync(m.MaNguoiDung.Value, id);

        byte[]? expected = null;
        if (!string.IsNullOrWhiteSpace(m.RowVersion))
        {
            try { expected = Convert.FromBase64String(m.RowVersion); }
            catch (FormatException) { throw AppException.BadRequest("RowVersion không hợp lệ."); }
        }

        var (tienSu, diUng, manTinh) = (bn.TienSuBenh, bn.DiUng, bn.BenhManTinh);
        ApplyTo(bn, m);
        // Chỉ bác sĩ được sửa nội dung chuyên môn; vai trò khác giữ nguyên giá trị cũ
        if (!_current.IsInRole(Role.BacSi)) (bn.TienSuBenh, bn.DiUng, bn.BenhManTinh) = (tienSu, diUng, manTinh);
        bn.NgayCapNhat = DateTime.UtcNow;
        if (!await _repo.UpdateAsync(bn, expected))    // WHERE row_version = @expected
            throw expected != null
                ? AppException.Conflict("Dữ liệu đã bị người khác thay đổi. Vui lòng tải lại và thử lại.")
                : AppException.NotFound("Không tìm thấy bệnh nhân.");

        var after = bn.ToModel();
        await _audit.WriteAsync("UPDATE", "BENH_NHAN", id.ToString(), id, An(before), An(bn.ToModel()));
        return Che(after);
    }

    public async Task DeleteAsync(int id)
    {
        var bn = await _repo.GetByIdAsync(id) ?? throw AppException.NotFound("Không tìm thấy bệnh nhân.");
        var before = bn.ToModel();
        bn.DaXoa = true;                                // soft-delete
        bn.NgayCapNhat = DateTime.UtcNow;
        await _repo.UpdateAsync(bn, null);
        await _audit.WriteAsync("DELETE", "BENH_NHAN", id.ToString(), id, truoc: An(before));
    }

    // ---------------- private ----------------
    // Lễ tân/Admin không xem nội dung chuyên môn; dược sĩ chỉ cần dị ứng và bệnh mạn tính
    private BenhNhanModel Che(BenhNhanModel m)
    {
        if (_current.IsInRole(Role.BacSi) || IsPatientOnly()) return m;
        m.TienSuBenh = null;
        if (!_current.IsInRole(Role.DuocSi)) m.DiUng = m.BenhManTinh = null;
        return m;
    }

    // Không đưa nội dung chuyên môn vào nhật ký (admin đọc được nhật ký)
    private static BenhNhanModel An(BenhNhanModel m)
    {
        m.TienSuBenh = m.DiUng = m.BenhManTinh = null;
        return m;
    }

    private bool IsPatientOnly()
        => _current.IsInRole(Role.BenhNhan)
           && !_current.Roles.Any(r => r is Role.Admin or Role.LeTan or Role.BacSi or Role.DuocSi);

    private static void ValidateBusiness(BenhNhanSaveModel m)
    {
        if (m.NgaySinh is null || m.NgaySinh > DateOnly.FromDateTime(DateTime.UtcNow))
            throw AppException.BadRequest("Ngày sinh không hợp lệ.");
    }

    private async Task ValidateLinkAsync(int maNguoiDung, int? selfId)
    {
        _ = await _users.GetByIdAsync(maNguoiDung) ?? throw AppException.BadRequest("Tài khoản liên kết không tồn tại.");
        if (await _repo.UserLinkedAsync(maNguoiDung, selfId))
            throw AppException.Conflict("Tài khoản này đã liên kết với một hồ sơ bệnh nhân khác.");
    }

    private static void ApplyTo(BenhNhan bn, BenhNhanSaveModel m)
    {
        bn.HoTen = m.HoTen.Trim();
        bn.NgaySinh = m.NgaySinh!.Value;
        bn.GioiTinh = m.GioiTinh;
        bn.SoDienThoai = TextHelper.Clean(m.SoDienThoai);
        bn.Email = TextHelper.Clean(m.Email);
        bn.DiaChi = TextHelper.Clean(m.DiaChi);
        bn.SoCccd = TextHelper.Clean(m.SoCccd);
        bn.SoTheBaoHiem = TextHelper.Clean(m.SoTheBaoHiem);
        bn.NhomMau = TextHelper.Clean(m.NhomMau)?.ToUpperInvariant();
        bn.TienSuBenh = TextHelper.Clean(m.TienSuBenh);
        bn.DiUng = TextHelper.Clean(m.DiUng);
        bn.BenhManTinh = TextHelper.Clean(m.BenhManTinh);
        if (m.MaNguoiDung.HasValue) bn.MaNguoiDung = m.MaNguoiDung;
    }
}
