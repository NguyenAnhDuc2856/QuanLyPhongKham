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
    public DateTime NgayTao { get; set; }
    public DateTime? NgayCapNhat { get; set; }
    /// <summary>Base64 của rowversion - gửi lại khi cập nhật để chống ghi đè.</summary>
    public string RowVersion { get; set; } = "";
}
