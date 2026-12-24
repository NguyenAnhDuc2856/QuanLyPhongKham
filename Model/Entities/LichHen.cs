namespace Model.Entities;

public class LichHen
{
    public int MaLichHen { get; set; }
    public int MaBenhNhan { get; set; }
    public int MaBacSi { get; set; }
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
    // Lấy kèm khi JOIN
    public string TenBenhNhan { get; set; } = "";
    public string TenBacSi { get; set; } = "";
}

public class LichLamViec
{
    public int MaLichLamViec { get; set; }
    public int MaBacSi { get; set; }
    public byte ThuTrongTuan { get; set; }      // 1 = Thứ Hai ... 7 = Chủ nhật (giống sp_tao_lich_hen)
    public TimeSpan GioBatDau { get; set; }
    public TimeSpan GioKetThuc { get; set; }
    public short SoPhutMoiLuot { get; set; }
    public bool DangHoatDong { get; set; } = true;
}

public class LichNghiBacSi
{
    public int MaLichNghi { get; set; }
    public int MaBacSi { get; set; }
    public DateOnly NgayBatDau { get; set; }
    public DateOnly NgayKetThuc { get; set; }
    public string? LyDo { get; set; }
}
