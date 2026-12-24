using Model;

namespace DAL.Interfaces;

public interface IThongBaoRepository
{
    /// <summary>Tạo nhắc cho lịch ĐÃ XÁC NHẬN trong khoảng (tu, den] chưa có nhắc.</summary>
    Task<int> TaoNhacLichAsync(DateTime tu, DateTime den);
    Task<List<NhacLichModel>> GetCanGuiAsync();
    Task DanhDauDaGuiAsync(long maThongBao);
    Task DanhDauLoiAsync(long maThongBao, string loi);
    Task<List<NhacLichModel>> GetByLichHenAsync(int maLichHen);
}
