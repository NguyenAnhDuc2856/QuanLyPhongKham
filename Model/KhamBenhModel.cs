using System.ComponentModel.DataAnnotations;

namespace Model;

public class HoSoYTeModel
{
    public int MaBenhNhan { get; set; }
    public string HoTen { get; set; } = "";
    [RegularExpression(@"^(A|B|AB|O)[+-]?$", ErrorMessage = "Nhóm máu không hợp lệ.")] public string? NhomMau { get; set; }
    [StringLength(4000)] public string? TienSuBenh { get; set; }
    [StringLength(4000)] public string? DiUng { get; set; }
    [StringLength(4000)] public string? BenhManTinh { get; set; }
}

/// <summary>Nội dung chuyên môn của lượt khám (lưu nháp; chẩn đoán/kết luận bắt buộc khi hoàn thành).</summary>
public class LuotKhamSaveModel
{
    [StringLength(1000)] public string? TrieuChung { get; set; }
    [StringLength(1000)] public string? TienSuKham { get; set; }
    [Range(30.0, 45.0, ErrorMessage = "Nhiệt độ từ 30 đến 45.")] public decimal? NhietDo { get; set; }
    [RegularExpression(@"^\d{2,3}/\d{2,3}$", ErrorMessage = "Huyết áp dạng 120/80.")] public string? HuyetAp { get; set; }
    [Range(20, 300, ErrorMessage = "Nhịp tim từ 20 đến 300.")] public short? NhipTim { get; set; }
    [Range(0.5, 500, ErrorMessage = "Cân nặng không hợp lệ.")] public decimal? CanNang { get; set; }
    [Range(20.0, 300.0, ErrorMessage = "Chiều cao không hợp lệ.")] public decimal? ChieuCao { get; set; }
    [StringLength(1000)] public string? ChanDoan { get; set; }
    [StringLength(20)] public string? MaIcd { get; set; }
    [StringLength(1000)] public string? KetLuan { get; set; }
    [StringLength(1000)] public string? HuongDieuTri { get; set; }
    public DateOnly? NgayTaiKham { get; set; }
}

public class LuotKhamCreateModel : LuotKhamSaveModel
{
    [Required(ErrorMessage = "Mã lịch hẹn là bắt buộc.")] public int? MaLichHen { get; set; }
}

public class LyDoModel
{
    [Required(ErrorMessage = "Lý do là bắt buộc."), StringLength(255)] public string LyDo { get; set; } = "";
}

/// <summary>Trường nào người xem không có quyền sẽ là null.</summary>
public class LuotKhamModel : LuotKhamSaveModel
{
    public int MaLuotKham { get; set; }
    public int? MaLichHen { get; set; }
    public int MaBenhNhan { get; set; }
    public string TenBenhNhan { get; set; } = "";
    public int MaBacSi { get; set; }
    public string TenBacSi { get; set; } = "";
    public DateTime NgayKham { get; set; }
    public string TrangThai { get; set; } = "";
    public DateTime? KyLuc { get; set; }
    public List<ChiDinhModel>? ChiDinh { get; set; }
}

public class LuotKhamQuery : PagingQuery
{
    public int? MaBenhNhan { get; set; }
    public int? MaBacSi { get; set; }
    public DateOnly? TuNgay { get; set; }
    public DateOnly? DenNgay { get; set; }
}

public class LichSuLuotKhamModel
{
    public string HanhDong { get; set; } = "";
    public string? LyDo { get; set; }
    public int NguoiThucHien { get; set; }
    public string TenNguoiThucHien { get; set; } = "";
    public DateTime ThucHienLuc { get; set; }
}

public class DichVuModel
{
    public int MaDichVu { get; set; }
    public string MaSo { get; set; } = "";
    public string TenDichVu { get; set; } = "";
    public string LoaiDichVu { get; set; } = "";
    public decimal DonGia { get; set; }
    public bool DangApDung { get; set; }
}

public class DichVuSaveModel
{
    [Required, StringLength(30)] public string MaSo { get; set; } = "";
    [Required, StringLength(150)] public string TenDichVu { get; set; } = "";
    [Required, RegularExpression("^(Khám bệnh|Xét nghiệm|Chẩn đoán hình ảnh|Thủ thuật|Khác)$", ErrorMessage = "Loại dịch vụ không hợp lệ.")]
    public string LoaiDichVu { get; set; } = "";
    [Required, Range(0.0, 1_000_000_000.0, ErrorMessage = "Đơn giá không hợp lệ.")] public decimal? DonGia { get; set; }
    public bool DangApDung { get; set; } = true;
}

public class ChiDinhCreateModel
{
    [Required(ErrorMessage = "Dịch vụ là bắt buộc.")] public int? MaDichVu { get; set; }
}

public class ChiDinhModel
{
    public int MaChiDinh { get; set; }
    public int MaLuotKham { get; set; }
    public int MaDichVu { get; set; }
    public string TenDichVu { get; set; } = "";
    public string LoaiDichVu { get; set; } = "";
    public string TrangThai { get; set; } = "";
    public DateTime ChiDinhLuc { get; set; }
    public List<KetQuaModel> KetQua { get; set; } = new();
}

public class KetQuaModel
{
    public int MaChiDinh { get; set; }
    [Required, StringLength(150)] public string TenChiTieu { get; set; } = "";
    [Required, StringLength(4000)] public string KetQua { get; set; } = "";
    [StringLength(50)] public string? DonVi { get; set; }
    [StringLength(100)] public string? KhoangThamChieu { get; set; }
    public bool BatThuong { get; set; }
    [StringLength(500)] public string? TepDinhKem { get; set; }
}

public class NhapKetQuaModel
{
    [Required, MinLength(1, ErrorMessage = "Phải có ít nhất 1 kết quả.")] public List<KetQuaModel> KetQua { get; set; } = new();
    /// <summary>Bắt buộc khi sửa kết quả đã nhập.</summary>
    [StringLength(255)] public string? LyDo { get; set; }
}
