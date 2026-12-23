using BLL.Exceptions;
using BLL.Helper;
using BLL.Interfaces;
using DAL.Interfaces;
using Model;
using Model.Entities;

namespace BLL;

public class UserBusiness : IUserBusiness
{
    private readonly IUserRepository _users;
    private readonly ISessionRepository _sessions;
    private readonly IAuditLogBusiness _audit;
    private readonly ICurrentUser _current;

    public UserBusiness(IUserRepository users, ISessionRepository sessions, IAuditLogBusiness audit, ICurrentUser current)
    {
        _users = users;
        _sessions = sessions;
        _audit = audit;
        _current = current;
    }

    public async Task<PagedResult<UserModel>> SearchAsync(PagingQuery q, string? role)
    {
        var (items, total) = await _users.SearchAsync(q, role?.Trim().ToUpperInvariant());
        return new PagedResult<UserModel>
        {
            Items = items.Select(x => x.ToModel()).ToList(),
            Total = total,
            Page = Math.Max(q.Page, 1),
            PageSize = q.Take
        };
    }

    public async Task<UserModel> GetByIdAsync(int id)
    {
        var u = await _users.GetByIdAsync(id) ?? throw AppException.NotFound("Không tìm thấy người dùng.");
        return u.ToModel();
    }

    public async Task<UserModel> CreateAsync(UserCreateModel m)
    {
        var roles = NormalizeRoles(m.VaiTros);
        var username = m.TenDangNhap.Trim();
        var email = m.Email.Trim();

        if (await _users.UsernameExistsAsync(username)) throw AppException.Conflict("Tên đăng nhập đã tồn tại.");
        if (await _users.EmailExistsAsync(email)) throw AppException.Conflict("Email đã được sử dụng.");
        if (!PasswordHelper.IsStrong(m.MatKhau)) throw AppException.BadRequest(PasswordHelper.PolicyMessage);

        var u = new NguoiDung
        {
            TenDangNhap = username,
            HoTen = m.HoTen.Trim(),
            Email = email,
            SoDienThoai = TextHelper.Clean(m.SoDienThoai),
            MatKhauBam = PasswordHelper.Hash(m.MatKhau)
        };
        foreach (var r in roles) u.VaiTros.Add(new NguoiDungVaiTro { MaVaiTro = r });
        ApplyProfiles(u, roles, m.ChuyenKhoa, m.SoChungChiHanhNghe, m.PhiKham);

        await _users.AddAsync(u);                       // nguoi_dung + vai trò + hồ sơ bác sĩ/dược sĩ trong 1 transaction

        var result = u.ToModel();
        await _audit.WriteAsync("CREATE", "NGUOI_DUNG", u.MaNguoiDung.ToString(), sau: result);
        return result;
    }

    public async Task<UserModel> UpdateAsync(int id, UserUpdateModel m)
    {
        var u = await _users.GetByIdAsync(id) ?? throw AppException.NotFound("Không tìm thấy người dùng.");
        var before = u.ToModel();
        var email = m.Email.Trim();

        if (id == _current.UserId && !m.DangHoatDong)
            throw AppException.BadRequest("Không thể tự vô hiệu hóa tài khoản của chính mình.");
        if (await _users.EmailExistsAsync(email, id)) throw AppException.Conflict("Email đã được sử dụng.");

        u.HoTen = m.HoTen.Trim();
        u.Email = email;
        u.SoDienThoai = TextHelper.Clean(m.SoDienThoai);
        u.DangHoatDong = m.DangHoatDong;
        u.NgayCapNhat = DateTime.UtcNow;

        if (m.VaiTros != null)
        {
            var roles = NormalizeRoles(m.VaiTros);
            if (id == _current.UserId && !roles.Contains(Role.Admin))
                throw AppException.BadRequest("Không thể tự gỡ vai trò Quản trị viên của chính mình.");

            foreach (var old in u.VaiTros.Where(v => !roles.Contains(v.MaVaiTro)).ToList())
                u.VaiTros.Remove(old);
            foreach (var r in roles.Where(r => u.VaiTros.All(v => v.MaVaiTro != r)))
                u.VaiTros.Add(new NguoiDungVaiTro { MaNguoiDung = u.MaNguoiDung, MaVaiTro = r });

            ApplyProfiles(u, roles, m.ChuyenKhoa, m.SoChungChiHanhNghe, m.PhiKham);
        }

        await _users.UpdateAsync(u, syncRoles: m.VaiTros != null);
        if (!u.DangHoatDong) await _sessions.RevokeAllAsync(u.MaNguoiDung);

        var after = u.ToModel();
        await _audit.WriteAsync("UPDATE", "NGUOI_DUNG", id.ToString(), truoc: before, sau: after);
        return after;
    }

    public async Task DeleteAsync(int id)
    {
        if (id == _current.UserId) throw AppException.BadRequest("Không thể xóa tài khoản của chính mình.");
        var u = await _users.GetByIdAsync(id) ?? throw AppException.NotFound("Không tìm thấy người dùng.");
        var before = u.ToModel();

        u.DaXoa = true;                                  // soft-delete
        u.DangHoatDong = false;
        u.NgayCapNhat = DateTime.UtcNow;
        await _users.UpdateAsync(u);
        await _sessions.RevokeAllAsync(id);
        await _audit.WriteAsync("DELETE", "NGUOI_DUNG", id.ToString(), truoc: before);
    }

    public async Task ResetPasswordAsync(int id, string matKhauMoi)
    {
        var u = await _users.GetByIdAsync(id) ?? throw AppException.NotFound("Không tìm thấy người dùng.");
        if (!PasswordHelper.IsStrong(matKhauMoi)) throw AppException.BadRequest(PasswordHelper.PolicyMessage);

        u.MatKhauBam = PasswordHelper.Hash(matKhauMoi);
        u.SoLanDangNhapSai = 0;
        u.KhoaDenLuc = null;
        u.NgayCapNhat = DateTime.UtcNow;
        await _users.UpdateAsync(u);
        await _sessions.RevokeAllAsync(id);
        await _audit.WriteAsync("RESET_PASSWORD", "NGUOI_DUNG", id.ToString());
    }

    // ---------------- private ----------------
    private static List<string> NormalizeRoles(IEnumerable<string>? input)
    {
        var roles = (input ?? Enumerable.Empty<string>())
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .Select(r => r.Trim().ToUpperInvariant()).Distinct().ToList();

        if (roles.Count == 0) throw AppException.BadRequest("Phải có ít nhất 1 vai trò.");
        var invalid = roles.Where(r => !Role.All.Contains(r)).ToList();
        if (invalid.Count > 0)
            throw AppException.BadRequest($"Vai trò không hợp lệ: {string.Join(", ", invalid)}. Hợp lệ: {string.Join(", ", Role.All)}.");
        return roles;
    }

    /// <summary>Tạo / bật / tắt hồ sơ bác sĩ, dược sĩ theo vai trò.</summary>
    private static void ApplyProfiles(NguoiDung u, List<string> roles, string? chuyenKhoa, string? chungChi, decimal? phiKham)
    {
        if (roles.Contains(Role.BacSi))
        {
            if (u.BacSi == null)
            {
                if (string.IsNullOrWhiteSpace(chuyenKhoa))
                    throw AppException.BadRequest("Vai trò Bác sĩ yêu cầu nhập chuyên khoa.");
                u.BacSi = new BacSi
                {
                    ChuyenKhoa = chuyenKhoa.Trim(),
                    SoChungChiHanhNghe = TextHelper.Clean(chungChi),
                    PhiKham = phiKham ?? 0
                };
            }
            else u.BacSi.DangHoatDong = true;
        }
        else if (u.BacSi != null) u.BacSi.DangHoatDong = false;

        if (roles.Contains(Role.DuocSi))
        {
            if (u.DuocSi == null) u.DuocSi = new DuocSi { SoChungChiHanhNghe = TextHelper.Clean(chungChi) };
            else u.DuocSi.DangHoatDong = true;
        }
        else if (u.DuocSi != null) u.DuocSi.DangHoatDong = false;
    }
}
