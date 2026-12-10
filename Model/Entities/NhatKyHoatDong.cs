namespace Model.Entities;

public class NhatKyHoatDong
{
    public long MaNhatKy { get; set; }
    public int? MaNguoiDung { get; set; }
    public string HanhDong { get; set; } = "";
    public string DoiTuong { get; set; } = "";
    public string? MaDoiTuong { get; set; }
    public int? MaBenhNhan { get; set; }
    public string? DuLieuTruoc { get; set; }   // JSON (CHECK ISJSON)
    public string? DuLieuSau { get; set; }     // JSON
    public string? DiaChiIp { get; set; }
    public string? MaTheoDoi { get; set; }
    public DateTime XayRaLuc { get; set; } = DateTime.UtcNow;
}
