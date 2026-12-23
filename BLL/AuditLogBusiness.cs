using System.Text.Encodings.Web;
using System.Text.Json;
using BLL.Helper;
using BLL.Interfaces;
using DAL.Interfaces;
using Model;
using Model.Entities;

namespace BLL;

public class AuditLogBusiness : IAuditLogBusiness
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping   // giữ nguyên tiếng Việt
    };

    private readonly IAuditLogRepository _repo;
    private readonly ICurrentUser _current;

    public AuditLogBusiness(IAuditLogRepository repo, ICurrentUser current)
    {
        _repo = repo;
        _current = current;
    }

    public Task WriteAsync(string hanhDong, string doiTuong, string? maDoiTuong = null,
        int? maBenhNhan = null, object? truoc = null, object? sau = null, int? maNguoiDung = null)
    {
        var entry = new NhatKyHoatDong
        {
            MaNguoiDung = maNguoiDung ?? _current.UserId,
            HanhDong = hanhDong,
            DoiTuong = doiTuong,
            MaDoiTuong = TextHelper.Cut(maDoiTuong, 50),
            MaBenhNhan = maBenhNhan,
            DuLieuTruoc = truoc == null ? null : JsonSerializer.Serialize(truoc, JsonOpts),
            DuLieuSau = sau == null ? null : JsonSerializer.Serialize(sau, JsonOpts),
            DiaChiIp = TextHelper.Cut(_current.IpAddress, 45),
            MaTheoDoi = TextHelper.Cut(_current.TraceId, 100),
            XayRaLuc = DateTime.UtcNow
        };
        return _repo.AddAsync(entry);
    }

    public async Task<PagedResult<AuditLogModel>> SearchAsync(AuditLogQuery q)
    {
        var (items, total) = await _repo.SearchAsync(q);
        return new PagedResult<AuditLogModel>
        {
            Items = items.Select(x => x.ToModel()).ToList(),
            Total = total,
            Page = Math.Max(q.Page, 1),
            PageSize = q.Take
        };
    }
}
