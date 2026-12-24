using System.ComponentModel.DataAnnotations;

namespace Model;

public static class TrangThaiLichHen
{
    public const string ChoXacNhan = "CHO_XAC_NHAN";
    public const string DaXacNhan = "DA_XAC_NHAN";
    public const string DaDen = "DA_DEN";
    public const string DangKham = "DANG_KHAM";
    public const string HoanThanh = "HOAN_THANH";
    public const string DaHuy = "DA_HUY";
    public const string VangMat = "VANG_MAT";
}

public class LichHenModel
{
    public int MaLichHen { get; set; }
    public int MaBenhNhan { get; set; }
    public string TenBenhNhan { get; set; } = "";
    public int MaBacSi { get; set; }
    public string TenBacSi { get; set; } = "";
    public DateTime ThoiGianBatDau { get; set; }
    public DateTime ThoiGianKetThuc { get; set; }
    public string TrangThai { get; set; } = "";
    public string? LyDoKham { get; set; }
    public string KenhDat { get; set; } = "";
    public string? LyDoHuy { get; set; }
    public int NguoiTao { get; set; }
    public int? NguoiXacNhan { get; set; }
    public DateTime NgayTao { get; set; }
    public DateTime? NgayCapNhat { get; set; }
}

public class LichHenCreateModel
{
    /// <summary>Lễ tân/Admin bắt buộc nhập; bệnh nhân tự đặt thì hệ thống lấy hồ sơ của chính họ.</summary>
    public int? MaBenhNhan { get; set; }

    [Required(ErrorMessage = "Bác sĩ là bắt buộc.")] public int? MaBacSi { get; set; }

    /// <summary>Giờ Việt Nam, không kèm múi giờ. VD: 2027-01-04T08:00:00</summary>
    [Required(ErrorMessage = "Thời gian bắt đầu là bắt buộc.")] public DateTime? ThoiGianBatDau { get; set; }

    /// <summary>Bỏ trống = đúng 1 lượt khám.</summary>
    public DateTime? ThoiGianKetThuc { get; set; }

    [Required(ErrorMessage = "Lý do khám là bắt buộc."), StringLength(255)] public string LyDoKham { get; set; } = "";

    [RegularExpression("^(TAI_QUAY|TRUC_TUYEN|DIEN_THOAI)$", ErrorMessage = "Kênh đặt không hợp lệ.")]
    public string KenhDat { get; set; } = "TAI_QUAY";
}

public class DoiLichModel
{
    /// <summary>Bỏ trống = giữ bác sĩ cũ.</summary>
    public int? MaBacSi { get; set; }
    [Required(ErrorMessage = "Thời gian bắt đầu mới là bắt buộc.")] public DateTime? ThoiGianBatDau { get; set; }
    public DateTime? ThoiGianKetThuc { get; set; }
    [StringLength(255)] public string? LyDo { get; set; }
}

public class HuyLichModel
{
    [Required(ErrorMessage = "Lý do hủy là bắt buộc."), StringLength(255)] public string LyDo { get; set; } = "";
}

public class LichHenQuery : PagingQuery
{
    public int? MaBacSi { get; set; }
    public int? MaBenhNhan { get; set; }
    public string? TrangThai { get; set; }
    public DateOnly? TuNgay { get; set; }
    public DateOnly? DenNgay { get; set; }
}

public class LichSuLichHenModel
{
    public long MaLichSu { get; set; }
    public string HanhDong { get; set; } = "";
    public string? TrangThaiCu { get; set; }
    public string TrangThaiMoi { get; set; } = "";
    public int? MaBacSiCu { get; set; }
    public int MaBacSiMoi { get; set; }
    public DateTime? BatDauCu { get; set; }
    public DateTime BatDauMoi { get; set; }
    public string? LyDo { get; set; }
    public int NguoiThucHien { get; set; }
    public string TenNguoiThucHien { get; set; } = "";
    public DateTime ThucHienLuc { get; set; }
}

public class NhacLichModel
{
    public long MaThongBao { get; set; }
    public int MaLichHen { get; set; }
    public string KenhGui { get; set; } = "";
    public string LoaiThongBao { get; set; } = "";
    public string? NguoiNhan { get; set; }
    public string? TieuDe { get; set; }
    public string NoiDung { get; set; } = "";
    public string TrangThai { get; set; } = "";
    public DateTime HenGuiLuc { get; set; }
    public DateTime? DaGuiLuc { get; set; }
    public int SoLanThuLai { get; set; }
    public string? LoiGanNhat { get; set; }
}

public class KetQuaNhacLich
{
    public int SoNhacTaoMoi { get; set; }
    public int DaGui { get; set; }
    public int GuiLoi { get; set; }
}
