namespace Model;

public class AuditLogModel
{
    public long MaNhatKy { get; set; }
    public int? MaNguoiDung { get; set; }
    public string HanhDong { get; set; } = "";
    public string DoiTuong { get; set; } = "";
    public string? MaDoiTuong { get; set; }
    public int? MaBenhNhan { get; set; }
    public string? DuLieuTruoc { get; set; }
    public string? DuLieuSau { get; set; }
    public string? DiaChiIp { get; set; }
    public string? MaTheoDoi { get; set; }
    public DateTime XayRaLuc { get; set; }
}

public class AuditLogQuery : PagingQuery
{
    public int? MaNguoiDung { get; set; }
    public int? MaBenhNhan { get; set; }
    public string? HanhDong { get; set; }
    public string? DoiTuong { get; set; }
    public DateTime? TuNgay { get; set; }
    public DateTime? DenNgay { get; set; }
}
