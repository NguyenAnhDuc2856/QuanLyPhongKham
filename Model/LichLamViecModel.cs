using System.ComponentModel.DataAnnotations;

namespace Model;

public class LichLamViecModel
{
    public int MaLichLamViec { get; set; }
    public int MaBacSi { get; set; }
    public int ThuTrongTuan { get; set; }
    public TimeOnly GioBatDau { get; set; }
    public TimeOnly GioKetThuc { get; set; }
    public int SoPhutMoiLuot { get; set; }
    public bool DangHoatDong { get; set; }
}

public class LichLamViecSaveModel
{
    /// <summary>1 = Thứ Hai ... 7 = Chủ nhật.</summary>
    [Required, Range(1, 7, ErrorMessage = "Thứ trong tuần từ 1 (Thứ Hai) đến 7 (Chủ nhật).")]
    public int? ThuTrongTuan { get; set; }
    [Required(ErrorMessage = "Giờ bắt đầu là bắt buộc.")] public TimeOnly? GioBatDau { get; set; }
    [Required(ErrorMessage = "Giờ kết thúc là bắt buộc.")] public TimeOnly? GioKetThuc { get; set; }
    [Range(5, 240, ErrorMessage = "Số phút mỗi lượt từ 5 đến 240.")] public int SoPhutMoiLuot { get; set; } = 30;
    public bool DangHoatDong { get; set; } = true;
}

public class LichNghiModel
{
    public int MaLichNghi { get; set; }
    public int MaBacSi { get; set; }
    public DateOnly NgayBatDau { get; set; }
    public DateOnly NgayKetThuc { get; set; }
    public string? LyDo { get; set; }
}

public class LichNghiSaveModel
{
    [Required(ErrorMessage = "Ngày bắt đầu là bắt buộc.")] public DateOnly? NgayBatDau { get; set; }
    [Required(ErrorMessage = "Ngày kết thúc là bắt buộc.")] public DateOnly? NgayKetThuc { get; set; }
    [StringLength(255)] public string? LyDo { get; set; }
}

public class KhungGioModel
{
    public DateTime BatDau { get; set; }
    public DateTime KetThuc { get; set; }
    public bool ConTrong { get; set; }
}
