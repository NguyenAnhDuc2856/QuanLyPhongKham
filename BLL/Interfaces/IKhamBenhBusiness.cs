using Model;

namespace BLL.Interfaces;

public interface IKhamBenhBusiness
{
    Task<PagedResult<LuotKhamModel>> SearchAsync(LuotKhamQuery q);
    Task<LuotKhamModel> GetAsync(int id);
    Task<LuotKhamModel> CreateAsync(LuotKhamCreateModel m);
    Task<LuotKhamModel> UpdateAsync(int id, LuotKhamSaveModel m);
    Task<LuotKhamModel> HoanThanhAsync(int id);
    Task MoLaiAsync(int id, LyDoModel m);
    Task<List<LichSuLuotKhamModel>> GetLichSuAsync(int id);
    Task<ChiDinhModel> ThemChiDinhAsync(int maLuotKham, ChiDinhCreateModel m);
    Task HuyChiDinhAsync(int maChiDinh);
    Task ThucHienAsync(int maChiDinh);
    Task NhapKetQuaAsync(int maChiDinh, NhapKetQuaModel m);
    Task<HoSoYTeModel> GetHoSoAsync(int maBenhNhan);
    Task<HoSoYTeModel> UpdateHoSoAsync(int maBenhNhan, HoSoYTeModel m);
}
