using Model.Entities;

namespace DAL.Interfaces;

public interface IAuditLogRepository
{
    Task AddAsync(NhatKyHoatDong entry);
}
