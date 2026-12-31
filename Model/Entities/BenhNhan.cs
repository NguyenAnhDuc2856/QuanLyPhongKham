namespace Model.Entities;

public class BenhNhan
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
    public DateTime NgayTao { get; set; } = DateTime.UtcNow;
    public DateTime? NgayCapNhat { get; set; }
    public bool DaXoa { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}
