using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using BLL.Exceptions;
using BLL.Helper;
using BLL.Interfaces;
using DAL.Interfaces;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Model;
using Model.Entities;
using Model.Settings;

namespace BLL;

public class AuthBusiness : IAuthBusiness
{
    private const int MaxFailedAttempts = 5;
    private const int LockMinutes = 15;
    private const string InvalidCredentials = "Sai tên đăng nhập hoặc mật khẩu.";

    private readonly IUserRepository _users;
    private readonly ISessionRepository _sessions;
    private readonly IAuditLogBusiness _audit;
    private readonly ICurrentUser _current;
    private readonly JwtSettings _jwt;

    public AuthBusiness(IUserRepository users, ISessionRepository sessions, IAuditLogBusiness audit,
        ICurrentUser current, IOptions<JwtSettings> jwt)
    {
        _users = users;
        _sessions = sessions;
        _audit = audit;
        _current = current;
        _jwt = jwt.Value;
    }

    public async Task<AuthenticateModel> LoginAsync(LoginModel model)
    {
        var username = model.TenDangNhap.Trim();
        var user = await _users.GetByUsernameAsync(username);
        if (user == null)
        {
            await _audit.WriteAsync("LOGIN_FAILED", "AUTH", username);
            throw AppException.Unauthorized(InvalidCredentials);
        }

        var now = DateTime.UtcNow;
        if (user.KhoaDenLuc.HasValue && user.KhoaDenLuc > now)
            throw new AppException(423, $"Tài khoản đang bị khóa đến {user.KhoaDenLuc:HH:mm dd/MM/yyyy} (UTC) do đăng nhập sai nhiều lần.");

        if (!user.DangHoatDong)
            throw AppException.Forbidden("Tài khoản đã bị vô hiệu hóa.");

        if (!PasswordHelper.Verify(model.MatKhau, user.MatKhauBam))
        {
            user.SoLanDangNhapSai++;
            if (user.SoLanDangNhapSai >= MaxFailedAttempts)
            {
                user.KhoaDenLuc = now.AddMinutes(LockMinutes);
                user.SoLanDangNhapSai = 0;
            }
            await _users.UpdateAsync(user);
            await _audit.WriteAsync("LOGIN_FAILED", "AUTH", user.MaNguoiDung.ToString(), maNguoiDung: user.MaNguoiDung);
            throw AppException.Unauthorized(InvalidCredentials);
        }

        user.SoLanDangNhapSai = 0;
        user.KhoaDenLuc = null;
        await _users.UpdateAsync(user);
        var result = await IssueTokensAsync(user);
        await _audit.WriteAsync("LOGIN", "AUTH", user.MaNguoiDung.ToString(), maNguoiDung: user.MaNguoiDung);
        return result;
    }

    public async Task<AuthenticateModel> RefreshAsync(string refreshToken)
    {
        var session = await _sessions.GetByHashAsync(Sha256(refreshToken));
        if (session?.NguoiDung == null)
            throw AppException.Unauthorized("Refresh token không hợp lệ.");

        if (session.ThuHoiLuc != null)
        {
            // Token đã bị thu hồi mà vẫn được dùng lại => nghi bị đánh cắp, thu hồi toàn bộ phiên
            await _sessions.RevokeAllAsync(session.MaNguoiDung);
            throw AppException.Unauthorized("Refresh token đã bị thu hồi.");
        }
        if (session.HetHanLuc <= DateTime.UtcNow)
            throw AppException.Unauthorized("Refresh token đã hết hạn.");

        var user = session.NguoiDung;
        if (!user.DangHoatDong)
            throw AppException.Forbidden("Tài khoản đã bị vô hiệu hóa.");

        await _sessions.RevokeAsync(session.MaPhien);   // xoay vòng token
        return await IssueTokensAsync(user);
    }

    public async Task LogoutAsync(string refreshToken)
    {
        var session = await _sessions.GetByHashAsync(Sha256(refreshToken));
        if (session == null || session.MaNguoiDung != _current.UserId) return;
        if (session.ThuHoiLuc == null)
            await _sessions.RevokeAsync(session.MaPhien);
        await _audit.WriteAsync("LOGOUT", "AUTH", session.MaNguoiDung.ToString());
    }

    public async Task<UserModel> GetMeAsync()
    {
        var user = await RequireCurrentUserAsync();
        return user.ToModel();
    }

    public async Task ChangePasswordAsync(ChangePasswordModel model)
    {
        var user = await RequireCurrentUserAsync();
        if (!PasswordHelper.Verify(model.MatKhauCu, user.MatKhauBam))
            throw AppException.BadRequest("Mật khẩu hiện tại không đúng.");
        if (!PasswordHelper.IsStrong(model.MatKhauMoi))
            throw AppException.BadRequest(PasswordHelper.PolicyMessage);

        user.MatKhauBam = PasswordHelper.Hash(model.MatKhauMoi);
        user.NgayCapNhat = DateTime.UtcNow;
        await _users.UpdateAsync(user);
        await _sessions.RevokeAllAsync(user.MaNguoiDung);
        await _audit.WriteAsync("PASSWORD_CHANGE", "NGUOI_DUNG", user.MaNguoiDung.ToString());
    }

    // ---------------- private ----------------
    private async Task<Model.Entities.NguoiDung> RequireCurrentUserAsync()
    {
        if (_current.UserId is not int id) throw AppException.Unauthorized("Chưa đăng nhập.");
        return await _users.GetByIdAsync(id) ?? throw AppException.Unauthorized("Tài khoản không tồn tại.");
    }

    private async Task<AuthenticateModel> IssueTokensAsync(Model.Entities.NguoiDung user)
    {
        var now = DateTime.UtcNow;
        var accessExpires = now.AddMinutes(_jwt.AccessTokenMinutes);
        var refreshExpires = now.AddDays(_jwt.RefreshTokenDays);

        var refreshToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));

        await _sessions.AddAsync(new PhienDangNhap
        {
            MaNguoiDung = user.MaNguoiDung,
            RefreshTokenBam = Sha256(refreshToken),            // DB chỉ lưu bản băm
            ThietBi = TextHelper.Cut(_current.UserAgent, 200),
            DiaChiIp = TextHelper.Cut(_current.IpAddress, 45),
            TaoLuc = now,
            HetHanLuc = refreshExpires
        });

        return new AuthenticateModel
        {
            AccessToken = CreateAccessToken(user, now, accessExpires),
            AccessTokenHetHan = accessExpires,
            RefreshToken = refreshToken,
            RefreshTokenHetHan = refreshExpires,
            User = user.ToModel()
        };
    }

    private string CreateAccessToken(Model.Entities.NguoiDung user, DateTime now, DateTime expires)
    {
        var claims = new List<Claim>
        {
            new("sub", user.MaNguoiDung.ToString()),
            new("username", user.TenDangNhap),
            new("name", user.HoTen),
            new("jti", Guid.NewGuid().ToString())
        };
        claims.AddRange(user.VaiTros.Select(v => new Claim("role", v.MaVaiTro)));

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.Key));
        var token = new JwtSecurityToken(_jwt.Issuer, _jwt.Audience, claims,
            notBefore: now, expires: expires,
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static string Sha256(string input)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(input)));
}
