using BLL.Exceptions;
using BLL.Helper;
using BLL.Interfaces;
using DAL.Interfaces;
using Microsoft.Extensions.Options;
using Model;
using Model.Entities;
using Model.Settings;
using TT = Model.TrangThaiLichHen;

namespace BLL;

public class LichHenBusiness : ILichHenBusiness
{
    /// <summary>Vòng đời trạng thái. DANG_KHAM / HOAN_THANH do phân hệ khám bệnh gọi.</summary>
    private static readonly Dictionary<string, string[]> VongDoi = new()
    {
        [TT.ChoXacNhan] = new[] { TT.DaXacNhan, TT.DaHuy },
        [TT.DaXacNhan] = new[] { TT.DaDen, TT.VangMat, TT.DaHuy },
        [TT.DaDen] = new[] { TT.DangKham },
        [TT.DangKham] = new[] { TT.HoanThanh }
    };

    private readonly ILichHenRepository _repo;
    private readonly IBenhNhanRepository _benhNhan;
    private readonly IThongBaoRepository _thongBao;
    private readonly ILichLamViecBusiness _lich;
    private readonly IAuditLogBusiness _audit;
    private readonly ICurrentUser _current;
    private readonly LichHenSettings _cfg;

    public LichHenBusiness(ILichHenRepository repo, IBenhNhanRepository benhNhan, IThongBaoRepository thongBao,
        ILichLamViecBusiness lich, IAuditLogBusiness audit, ICurrentUser current, IOptions<LichHenSettings> cfg)
    {
        _repo = repo;
        _benhNhan = benhNhan;
        _thongBao = thongBao;
        _lich = lich;
        _audit = audit;
        _current = current;
        _cfg = cfg.Value;
    }

    private int UserId => _current.UserId ?? throw AppException.Unauthorized("Chưa đăng nhập.");
    private bool LaQuay => _current.IsInRole(Role.Admin) || _current.IsInRole(Role.LeTan);

    public async Task<PagedResult<LichHenModel>> SearchAsync(LichHenQuery q)
    {
        // Ngoài lễ tân/admin: ép bộ lọc theo chính người đăng nhập
        if (!LaQuay)
        {
            if (_current.IsInRole(Role.BacSi))
                q.MaBacSi = await _repo.GetMaBacSiByUserAsync(UserId)
                            ?? throw AppException.Forbidden("Tài khoản chưa có hồ sơ bác sĩ.");
            else
                q.MaBenhNhan = (await HoSoCuaToiAsync()).MaBenhNhan;
        }
        var (items, total) = await _repo.SearchAsync(q);
        return new PagedResult<LichHenModel>
        {
            Items = items.Select(ToModel).ToList(), Total = total, Page = Math.Max(q.Page, 1), PageSize = q.Take
        };
    }

    public async Task<LichHenModel> GetByIdAsync(int id) => ToModel(await LayAsync(id));

    public async Task<LichHenModel> CreateAsync(LichHenCreateModel m)
    {
        int maBenhNhan;
        var kenh = m.KenhDat;
        if (LaQuay)
        {
            maBenhNhan = m.MaBenhNhan ?? throw AppException.BadRequest("Bệnh nhân là bắt buộc.");
            _ = await _benhNhan.GetByIdAsync(maBenhNhan) ?? throw AppException.NotFound("Không tìm thấy bệnh nhân.");
        }
        else
        {
            maBenhNhan = (await HoSoCuaToiAsync()).MaBenhNhan;
            kenh = "TRUC_TUYEN";
        }
        if (string.IsNullOrWhiteSpace(m.LyDoKham)) throw AppException.BadRequest("Lý do khám là bắt buộc.");

        var batDau = m.ThoiGianBatDau!.Value;
        var ketThuc = await _lich.KiemTraThoiGianAsync(m.MaBacSi!.Value, batDau, m.ThoiGianKetThuc);

        // Kiểm tra trùng nằm trong sp_tao_lich_hen (có khóa) => lỗi 51008/51009
        var id = await _repo.TaoAsync(new LichHen
        {
            MaBenhNhan = maBenhNhan, MaBacSi = m.MaBacSi.Value, ThoiGianBatDau = batDau, ThoiGianKetThuc = ketThuc,
            LyDoKham = m.LyDoKham.Trim(), KenhDat = kenh, NguoiTao = UserId
        });
        var result = ToModel(await LayAsync(id));
        await _audit.WriteAsync("CREATE", "LICH_HEN", id.ToString(), maBenhNhan, sau: result);
        return result;
    }

    public async Task<LichHenModel> DoiLichAsync(int id, DoiLichModel m)
    {
        var cu = await LayAsync(id);
        if (cu.TrangThai is not (TT.ChoXacNhan or TT.DaXacNhan))
            throw AppException.Conflict($"Không thể đổi lịch ở trạng thái {cu.TrangThai}.");
        ChanBenhNhanSuaLichDaQua(cu);

        var maBacSi = m.MaBacSi ?? cu.MaBacSi;
        var batDau = m.ThoiGianBatDau!.Value;
        var ketThuc = await _lich.KiemTraThoiGianAsync(maBacSi, batDau, m.ThoiGianKetThuc);

        var kq = await _repo.DoiLichAsync(cu, maBacSi, batDau, ketThuc, TextHelper.Clean(m.LyDo), UserId);
        if (kq != KetQuaDoiLich.ThanhCong)
            throw AppException.Conflict(kq switch
            {
                KetQuaDoiLich.TrungBacSi => "Bác sĩ đã có lịch hẹn bị trùng thời gian.",
                KetQuaDoiLich.TrungBenhNhan => "Bệnh nhân đã có lịch hẹn khác trong khung giờ này.",
                KetQuaDoiLich.TrangThaiDaDoi => "Lịch hẹn vừa được người khác thay đổi. Vui lòng tải lại.",
                _ => "Hệ thống đang bận, vui lòng thử lại."
            });

        var moi = ToModel(await LayAsync(id));
        await _audit.WriteAsync("UPDATE", "LICH_HEN", id.ToString(), cu.MaBenhNhan, ToModel(cu), moi);
        return moi;
    }

    public async Task<LichHenModel> XacNhanAsync(int id)
    {
        var x = await LayAsync(id);
        KiemTraChuyen(x, TT.DaXacNhan);
        if (x.ThoiGianBatDau <= GioViet.Now) throw AppException.Conflict("Lịch hẹn đã qua giờ, không thể xác nhận.");
        return await ChuyenAsync(x, TT.DaXacNhan, "XAC_NHAN", null);
    }

    public async Task<LichHenModel> CheckInAsync(int id)
    {
        var x = await LayAsync(id);
        KiemTraChuyen(x, TT.DaDen);
        if (_cfg.KiemTraThoiDiem && x.ThoiGianBatDau.Date != GioViet.Now.Date)
            throw AppException.Conflict("Chỉ được check-in trong ngày hẹn.");
        return await ChuyenAsync(x, TT.DaDen, "CHECK_IN", null);
    }

    public async Task<LichHenModel> VangMatAsync(int id)
    {
        var x = await LayAsync(id);
        KiemTraChuyen(x, TT.VangMat);
        if (_cfg.KiemTraThoiDiem && x.ThoiGianBatDau > GioViet.Now)
            throw AppException.Conflict("Chưa đến giờ hẹn, không thể đánh dấu vắng mặt.");
        return await ChuyenAsync(x, TT.VangMat, "VANG_MAT", null);
    }

    public async Task<LichHenModel> HuyAsync(int id, HuyLichModel m)
    {
        var x = await LayAsync(id);
        if (string.IsNullOrWhiteSpace(m.LyDo)) throw AppException.BadRequest("Lý do hủy là bắt buộc.");
        KiemTraChuyen(x, TT.DaHuy);
        ChanBenhNhanSuaLichDaQua(x);
        return await ChuyenAsync(x, TT.DaHuy, "HUY", m.LyDo.Trim());
    }

    public async Task<List<LichSuLichHenModel>> GetLichSuAsync(int id)
    {
        await LayAsync(id);
        return await _repo.GetLichSuAsync(id);
    }

    public async Task<List<NhacLichModel>> GetNhacLichAsync(int id)
    {
        await LayAsync(id);
        return await _thongBao.GetByLichHenAsync(id);
    }

    // ---------------- private ----------------
    private async Task<BenhNhan> HoSoCuaToiAsync()
        => await _benhNhan.GetByUserIdAsync(UserId)
           ?? throw AppException.Forbidden("Tài khoản chưa được liên kết với hồ sơ bệnh nhân.");

    /// <summary>Lấy lịch hẹn và kiểm tra người đăng nhập được xem lịch này.</summary>
    private async Task<LichHen> LayAsync(int id)
    {
        var x = await _repo.GetByIdAsync(id) ?? throw AppException.NotFound("Không tìm thấy lịch hẹn.");
        if (LaQuay) return x;
        var duocXem = _current.IsInRole(Role.BacSi)
            ? await _repo.GetMaBacSiByUserAsync(UserId) == x.MaBacSi
            : (await HoSoCuaToiAsync()).MaBenhNhan == x.MaBenhNhan;
        return duocXem ? x : throw AppException.Forbidden("Bạn không có quyền với lịch hẹn này.");
    }

    private void ChanBenhNhanSuaLichDaQua(LichHen x)
    {
        if (!LaQuay && x.ThoiGianBatDau <= GioViet.Now)
            throw AppException.Conflict("Lịch hẹn đã qua giờ, vui lòng liên hệ lễ tân.");
    }

    private static void KiemTraChuyen(LichHen x, string moi)
    {
        if (!VongDoi.TryGetValue(x.TrangThai, out var hopLe) || !hopLe.Contains(moi))
            throw AppException.Conflict($"Không thể chuyển trạng thái từ {x.TrangThai} sang {moi}.");
    }

    private async Task<LichHenModel> ChuyenAsync(LichHen cu, string moi, string hanhDong, string? lyDo)
    {
        if (!await _repo.ChuyenTrangThaiAsync(cu, moi, hanhDong, lyDo, UserId))
            throw AppException.Conflict("Lịch hẹn vừa được người khác thay đổi. Vui lòng tải lại.");
        var result = ToModel(await LayAsync(cu.MaLichHen));
        await _audit.WriteAsync(hanhDong, "LICH_HEN", cu.MaLichHen.ToString(), cu.MaBenhNhan, ToModel(cu), result);
        return result;
    }

    private static LichHenModel ToModel(LichHen x) => new()
    {
        MaLichHen = x.MaLichHen, MaBenhNhan = x.MaBenhNhan, TenBenhNhan = x.TenBenhNhan,
        MaBacSi = x.MaBacSi, TenBacSi = x.TenBacSi,
        ThoiGianBatDau = x.ThoiGianBatDau, ThoiGianKetThuc = x.ThoiGianKetThuc, TrangThai = x.TrangThai,
        LyDoKham = x.LyDoKham, KenhDat = x.KenhDat, LyDoHuy = x.LyDoHuy, NguoiTao = x.NguoiTao,
        NguoiXacNhan = x.NguoiXacNhan, NgayTao = x.NgayTao, NgayCapNhat = x.NgayCapNhat
    };
}
