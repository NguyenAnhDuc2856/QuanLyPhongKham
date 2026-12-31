using Model;

namespace BLL.Interfaces;

public interface IDichVuBusiness
{
    Task<List<DichVuModel>> SearchAsync(string? keyword, string? loai, bool gomNgung);
    Task<DichVuModel> GetAsync(int id);
    Task<DichVuModel> CreateAsync(DichVuSaveModel m);
    Task<DichVuModel> UpdateAsync(int id, DichVuSaveModel m);
}
