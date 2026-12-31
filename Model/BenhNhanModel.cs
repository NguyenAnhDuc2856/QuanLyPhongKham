using System.ComponentModel.DataAnnotations;

namespace Model;

public class BenhNhanModel
{
    public int MaBenhNhan { get; set; }
    public int? MaNguoiDung { get; set; }
    public string MaHoSo { get; set; } = "";
    public string HoTen { get; set; } = "";
    public DateOnly NgaySinh { get; set; }
    public string GioiTinh { get; set; } = "";
    public string? SoDienThoai { get; set; }
    public string? Email { get; set; }
    public string? DiaChi { get; set; }
    public string? SoCccd { get; set; }
    public string? SoTheBaoHiem { get; set; }
    public string? NhomMau { get; set; }
    public string? TienSuBenh { get; set; }
    public string? DiUng { get; set; }
    public string? BenhManTinh { get; set; }
    public DateTime NgayTao { get; set; }
    public DateTime? NgayCapNhat { get; set; }
    /// <summary>Base64 của rowversion - gửi lại khi cập nhật để chống ghi đè.</summary>
    public string RowVersion { get; set; } = "";
}

public class BenhNhanSaveModel
{
    [Required(ErrorMessage = "Họ tên là bắt buộc."), StringLength(100)]
    public string HoTen { get; set; } = "";

    [Required(ErrorMessage = "Ngày sinh là bắt buộc.")]
    public DateOnly? NgaySinh { get; set; }

    [Required, RegularExpression("^(Nam|Nữ|Khác)$", ErrorMessage = "Giới tính phải là Nam, Nữ hoặc Khác.")]
    public string GioiTinh { get; set; } = "";

    [RegularExpression(@"^[0-9+\-\s]{8,20}$", ErrorMessage = "Số điện thoại không hợp lệ.")]
    public string? SoDienThoai { get; set; }

    [EmailAddress, StringLength(150)] public string? Email { get; set; }
    [StringLength(255)] public string? DiaChi { get; set; }
    [StringLength(20)] public string? SoCccd { get; set; }
    [StringLength(30)] public string? SoTheBaoHiem { get; set; }
    [RegularExpression(@"^(A|B|AB|O)[+-]?$", ErrorMessage = "Nhóm máu không hợp lệ.")]
    public string? NhomMau { get; set; }
    public string? TienSuBenh { get; set; }
    public string? DiUng { get; set; }
    public string? BenhManTinh { get; set; }

    /// <summary>Liên kết tài khoản bệnh nhân (tuỳ chọn).</summary>
    public int? MaNguoiDung { get; set; }

    /// <summary>Chỉ dùng khi cập nhật (optimistic concurrency).</summary>
    public string? RowVersion { get; set; }
}
