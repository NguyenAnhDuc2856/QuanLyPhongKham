using System.ComponentModel.DataAnnotations;

namespace Model;

public class BacSiModel
{
    public int MaBacSi { get; set; }
    public int MaNguoiDung { get; set; }
    public string HoTen { get; set; } = "";
    public string Email { get; set; } = "";
    public string? SoDienThoai { get; set; }
    public string ChuyenKhoa { get; set; } = "";
    public string? SoChungChiHanhNghe { get; set; }
    public decimal PhiKham { get; set; }
    public bool DangHoatDong { get; set; }
}

public class BacSiUpdateModel
{
    [Required, StringLength(100)] public string ChuyenKhoa { get; set; } = "";
    [StringLength(50)] public string? SoChungChiHanhNghe { get; set; }
    [Range(0, 1_000_000_000)] public decimal PhiKham { get; set; }
    public bool DangHoatDong { get; set; } = true;
}
