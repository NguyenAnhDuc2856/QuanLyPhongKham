using Model;
using Model.Entities;

namespace DAL.Interfaces;

public interface IAuditLogRepository
{
    Task AddAsync(NhatKyHoatDong entry);
    Task<(List<NhatKyHoatDong> Items, int Total)> SearchAsync(AuditLogQuery q);
}
