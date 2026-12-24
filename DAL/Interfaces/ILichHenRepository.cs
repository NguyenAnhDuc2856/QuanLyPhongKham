using Model;
using Model.Entities;

namespace DAL.Interfaces;

public enum KetQuaDoiLich { ThanhCong, KhongKhoaDuoc, TrungBacSi, TrungBenhNhan, TrangThaiDaDoi }

public interface ILichHenRepository
{
    Task<LichHen?> GetByIdAsync(int id);
    Task<(List<LichHen> Items, int Total)> SearchAsync(LichHenQuery q);
    Task<int?> GetMaBacSiByUserAsync(int maNguoiDung);

    /// <summary>Lịch chưa hủy của bác sĩ giao với khoảng [tu, den).</summary>
    Task<List<LichHen>> GetBanAsync(int maBacSi, DateTime tu, DateTime den);

    /// <summary>Các lịch còn hiệu lực (chờ/đã xác nhận) từ thời điểm tu trở đi.</summary>
    Task<List<LichHen>> GetSapToiAsync(int maBacSi, DateTime tu);

    Task<int> TaoAsync(LichHen x);
    Task<KetQuaDoiLich> DoiLichAsync(LichHen cu, int maBacSi, DateTime batDau, DateTime ketThuc, string? lyDo, int nguoiThucHien);

    /// <summary>Chuyển trạng thái + ghi lịch sử trong 1 transaction. false = trạng thái đã bị người khác đổi.</summary>
    Task<bool> ChuyenTrangThaiAsync(LichHen cu, string trangThaiMoi, string hanhDong, string? lyDo, int nguoiThucHien);

    Task<List<LichSuLichHenModel>> GetLichSuAsync(int maLichHen);
}
