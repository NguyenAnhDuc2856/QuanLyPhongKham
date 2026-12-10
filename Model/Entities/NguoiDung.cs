namespace Model.Entities;

public class VaiTro
{
    public string MaVaiTro { get; set; } = "";
    public string TenVaiTro { get; set; } = "";
}

public class NguoiDung
{
    public int MaNguoiDung { get; set; }
    public string TenDangNhap { get; set; } = "";
    public string HoTen { get; set; } = "";
    public string Email { get; set; } = "";
    public string? SoDienThoai { get; set; }
    public string MatKhauBam { get; set; } = "";
    public bool DangHoatDong { get; set; } = true;
    public int SoLanDangNhapSai { get; set; }
    public DateTime? KhoaDenLuc { get; set; }
    public DateTime NgayTao { get; set; } = DateTime.UtcNow;
    public DateTime? NgayCapNhat { get; set; }
    public bool DaXoa { get; set; }

    public ICollection<NguoiDungVaiTro> VaiTros { get; set; } = new List<NguoiDungVaiTro>();
    public BacSi? BacSi { get; set; }
    public DuocSi? DuocSi { get; set; }
}

public class NguoiDungVaiTro
{
    public int MaNguoiDung { get; set; }
    public string MaVaiTro { get; set; } = "";
    public DateTime NgayGan { get; set; } = DateTime.UtcNow;

    public NguoiDung? NguoiDung { get; set; }
    public VaiTro? VaiTro { get; set; }
}

public class PhienDangNhap
{
    public long MaPhien { get; set; }
    public int MaNguoiDung { get; set; }
    public string RefreshTokenBam { get; set; } = "";
    public string? ThietBi { get; set; }
    public string? DiaChiIp { get; set; }
    public DateTime TaoLuc { get; set; } = DateTime.UtcNow;
    public DateTime HetHanLuc { get; set; }
    public DateTime? ThuHoiLuc { get; set; }

    public NguoiDung? NguoiDung { get; set; }
}
