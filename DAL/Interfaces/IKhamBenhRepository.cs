using Model;

namespace DAL.Interfaces;

/// <summary>Kết quả thao tác ghi trên lượt khám (đã khóa dòng lượt khám trong transaction).</summary>
public enum KetQuaGhi { ThanhCong, KhongTimThay, SaiTrangThai, TrungChiDinh, ConChiDinhCho }

public interface IKhamBenhRepository
{
    Task<LuotKhamModel?> GetAsync(int id);
    Task<(List<LuotKhamModel> Items, int Total)> SearchAsync(LuotKhamQuery q, bool chiDaKy);
    Task<List<LichSuLuotKhamModel>> GetLichSuAsync(int id);

    /// <summary>null = lịch hẹn không còn ở trạng thái đã check-in.</summary>
    Task<int?> TaoAsync(int maLichHen, LuotKhamSaveModel m, int nguoiLap);
    Task<KetQuaGhi> CapNhatAsync(int id, LuotKhamSaveModel m);
    Task<KetQuaGhi> HoanThanhAsync(int id, int nguoiKy);
    Task<KetQuaGhi> MoLaiAsync(int id, string lyDo, string noiDungTruoc, int nguoi);

    Task<List<ChiDinhModel>> GetChiDinhAsync(int maLuotKham);
    Task<ChiDinhModel?> GetChiDinhByIdAsync(int maChiDinh);
    Task<(KetQuaGhi Kq, int Id)> ThemChiDinhAsync(int maLuotKham, int maDichVu, int nguoi);
    Task<KetQuaGhi> DoiChiDinhAsync(int maLuotKham, int maChiDinh, string tu, string sang);
    Task<KetQuaGhi> NhapKetQuaAsync(int maLuotKham, int maChiDinh, string trangThaiCu, List<KetQuaModel> items,
        string? lyDo, string? noiDungTruoc, int nguoi);
}

public interface IDichVuRepository
{
    Task<DichVuModel?> GetAsync(int id);
    Task<List<DichVuModel>> SearchAsync(string? keyword, string? loai, bool gomNgung);
    Task<int> AddAsync(DichVuSaveModel m);
    Task UpdateAsync(int id, DichVuSaveModel m);
}
