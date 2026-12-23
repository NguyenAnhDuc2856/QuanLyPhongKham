using System.ComponentModel.DataAnnotations;

namespace Model;

public class LoginModel
{
    [Required(ErrorMessage = "Tên đăng nhập là bắt buộc.")]
    public string TenDangNhap { get; set; } = "";

    [Required(ErrorMessage = "Mật khẩu là bắt buộc.")]
    public string MatKhau { get; set; } = "";
}

public class RefreshTokenModel
{
    [Required(ErrorMessage = "Refresh token là bắt buộc.")]
    public string RefreshToken { get; set; } = "";
}

public class ChangePasswordModel
{
    [Required] public string MatKhauCu { get; set; } = "";

    [Required, MinLength(8, ErrorMessage = "Mật khẩu mới tối thiểu 8 ký tự.")]
    public string MatKhauMoi { get; set; } = "";
}

public class AuthenticateModel
{
    public string AccessToken { get; set; } = "";
    public DateTime AccessTokenHetHan { get; set; }
    public string RefreshToken { get; set; } = "";
    public DateTime RefreshTokenHetHan { get; set; }
    public UserModel User { get; set; } = new();
}
