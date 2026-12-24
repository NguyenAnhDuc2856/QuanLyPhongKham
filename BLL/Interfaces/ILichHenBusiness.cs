using Model;

namespace BLL.Interfaces;

public interface ILichHenBusiness
{
    Task<PagedResult<LichHenModel>> SearchAsync(LichHenQuery q);
    Task<LichHenModel> GetByIdAsync(int id);
    Task<LichHenModel> CreateAsync(LichHenCreateModel m);
    Task<LichHenModel> DoiLichAsync(int id, DoiLichModel m);
    Task<LichHenModel> XacNhanAsync(int id);
    Task<LichHenModel> CheckInAsync(int id);
    Task<LichHenModel> VangMatAsync(int id);
    Task<LichHenModel> HuyAsync(int id, HuyLichModel m);
    Task<List<LichSuLichHenModel>> GetLichSuAsync(int id);
    Task<List<NhacLichModel>> GetNhacLichAsync(int id);
}
