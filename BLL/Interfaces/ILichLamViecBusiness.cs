using Model;

namespace BLL.Interfaces;

public interface ILichLamViecBusiness
{
    Task<List<LichLamViecModel>> GetAsync(int maBacSi);
    Task<LichLamViecModel> CreateAsync(int maBacSi, LichLamViecSaveModel m);
    Task<LichLamViecModel> UpdateAsync(int maBacSi, int id, LichLamViecSaveModel m);
    Task DeleteAsync(int maBacSi, int id);
    Task<List<LichNghiModel>> GetNghiAsync(int maBacSi);
    Task<LichNghiModel> CreateNghiAsync(int maBacSi, LichNghiSaveModel m);
    Task DeleteNghiAsync(int maBacSi, int id);
    Task<List<KhungGioModel>> GetKhungGioAsync(int maBacSi, DateOnly ngay);

    /// <summary>Kiểm tra quá khứ, ca làm, lịch nghỉ. Trả về giờ kết thúc đã chuẩn hóa.</summary>
    Task<DateTime> KiemTraThoiGianAsync(int maBacSi, DateTime batDau, DateTime? ketThuc);
}
