using BLL.Exceptions;
using BLL.Interfaces;
using DAL.Interfaces;
using Model;

namespace BLL;

public class DichVuBusiness : IDichVuBusiness
{
    private readonly IDichVuRepository _repo;
    private readonly IAuditLogBusiness _audit;

    public DichVuBusiness(IDichVuRepository repo, IAuditLogBusiness audit)
    {
        _repo = repo;
        _audit = audit;
    }

    public Task<List<DichVuModel>> SearchAsync(string? keyword, string? loai, bool gomNgung)
        => _repo.SearchAsync(keyword, loai, gomNgung);

    public async Task<DichVuModel> GetAsync(int id)
        => await _repo.GetAsync(id) ?? throw AppException.NotFound("Không tìm thấy dịch vụ.");

    // Trùng mã số => SQL 2601/2627 => middleware trả 409
    public async Task<DichVuModel> CreateAsync(DichVuSaveModel m)
    {
        var id = await _repo.AddAsync(m);
        await _audit.WriteAsync("CREATE", "DICH_VU", id.ToString(), sau: m);
        return await GetAsync(id);
    }

    public async Task<DichVuModel> UpdateAsync(int id, DichVuSaveModel m)
    {
        var old = await GetAsync(id);
        await _repo.UpdateAsync(id, m);
        await _audit.WriteAsync("UPDATE", "DICH_VU", id.ToString(), truoc: old, sau: m);
        return await GetAsync(id);
    }
}
