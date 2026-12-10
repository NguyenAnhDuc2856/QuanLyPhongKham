using System.ComponentModel.DataAnnotations;

namespace Model;

public class UserModel
{
    public int MaNguoiDung { get; set; }
    public string TenDangNhap { get; set; } = "";
    public string HoTen { get; set; } = "";
    public string Email { get; set; } = "";
    public string? SoDienThoai { get; set; }
    public bool DangHoatDong { get; set; }
    public List<string> VaiTros { get; set; } = new();
    public int? MaBacSi { get; set; }
    public int? MaDuocSi { get; set; }
    public DateTime NgayTao { get; set; }
}

public class UserCreateModel
{
    [Required, RegularExpression(@"^[A-Za-z0-9._-]{4,60}$", ErrorMessage = "Tên đăng nhập 4-60 ký tự, chỉ gồm chữ, số, '.', '_', '-'.")]
    public string TenDangNhap { get; set; } = "";

    [Required, StringLength(100)] public string HoTen { get; set; } = "";
    [Required, EmailAddress, StringLength(150)] public string Email { get; set; } = "";
    [StringLength(20)] public string? SoDienThoai { get; set; }
    [Required] public string MatKhau { get; set; } = "";
    [Required, MinLength(1, ErrorMessage = "Phải có ít nhất 1 vai trò.")]
    public List<string> VaiTros { get; set; } = new();

    // Chỉ dùng khi có vai trò BAC_SI / DUOC_SI
    [StringLength(100)] public string? ChuyenKhoa { get; set; }
    [StringLength(50)] public string? SoChungChiHanhNghe { get; set; }
    [Range(0, 1_000_000_000)] public decimal? PhiKham { get; set; }
}

public class UserUpdateModel
{
    [Required, StringLength(100)] public string HoTen { get; set; } = "";
    [Required, EmailAddress, StringLength(150)] public string Email { get; set; } = "";
    [StringLength(20)] public string? SoDienThoai { get; set; }
    public bool DangHoatDong { get; set; } = true;

    /// <summary>null = giữ nguyên vai trò hiện tại.</summary>
    public List<string>? VaiTros { get; set; }

    [StringLength(100)] public string? ChuyenKhoa { get; set; }
    [StringLength(50)] public string? SoChungChiHanhNghe { get; set; }
    [Range(0, 1_000_000_000)] public decimal? PhiKham { get; set; }
}
