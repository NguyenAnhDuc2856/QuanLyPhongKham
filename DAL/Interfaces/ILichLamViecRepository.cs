using Model.Entities;

namespace DAL.Interfaces;

public interface ILichLamViecRepository
{
    Task<List<LichLamViec>> GetByBacSiAsync(int maBacSi);
    Task<int> AddAsync(LichLamViec x);
    Task UpdateAsync(LichLamViec x);
    Task DeleteAsync(int maLichLamViec);

    Task<List<LichNghiBacSi>> GetNghiAsync(int maBacSi);
    Task<bool> CoNghiAsync(int maBacSi, DateOnly ngay);
    Task<int> AddNghiAsync(LichNghiBacSi x);
    Task<bool> DeleteNghiAsync(int maBacSi, int maLichNghi);
}
