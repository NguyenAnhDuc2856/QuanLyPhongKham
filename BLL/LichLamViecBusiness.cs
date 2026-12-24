using BLL.Exceptions;
using BLL.Helper;
using BLL.Interfaces;
using DAL.Interfaces;
using Model;
using Model.Entities;

namespace BLL;

public class LichLamViecBusiness : ILichLamViecBusiness
{
    private readonly ILichLamViecRepository _repo;
    private readonly ILichHenRepository _lichHen;
    private readonly IBacSiRepository _bacSi;
    private readonly IAuditLogBusiness _audit;

    public LichLamViecBusiness(ILichLamViecRepository repo, ILichHenRepository lichHen, IBacSiRepository bacSi,
        IAuditLogBusiness audit)
    {
        _repo = repo;
        _lichHen = lichHen;
        _bacSi = bacSi;
        _audit = audit;
    }

    public async Task<List<LichLamViecModel>> GetAsync(int maBacSi)
    {
        await BacSiAsync(maBacSi);
        return (await _repo.GetByBacSiAsync(maBacSi)).Select(ToModel).ToList();
    }

    public async Task<LichLamViecModel> CreateAsync(int maBacSi, LichLamViecSaveModel m)
    {
        await BacSiAsync(maBacSi);
        var x = Build(maBacSi, 0, m);
        KiemTraChongCa(x, await _repo.GetByBacSiAsync(maBacSi));
        x.MaLichLamViec = await _repo.AddAsync(x);
        await _audit.WriteAsync("CREATE", "LICH_LAM_VIEC", x.MaLichLamViec.ToString(), sau: ToModel(x));
        return ToModel(x);
    }

    public async Task<LichLamViecModel> UpdateAsync(int maBacSi, int id, LichLamViecSaveModel m)
    {
        var all = await _repo.GetByBacSiAsync(maBacSi);
        var old = all.FirstOrDefault(c => c.MaLichLamViec == id) ?? throw AppException.NotFound("Không tìm thấy ca làm việc.");
        var x = Build(maBacSi, id, m);
        KiemTraChongCa(x, all);
        await KhongAnhHuongLichHenAsync(old, x);
        await _repo.UpdateAsync(x);
        await _audit.WriteAsync("UPDATE", "LICH_LAM_VIEC", id.ToString(), truoc: ToModel(old), sau: ToModel(x));
        return ToModel(x);
    }

    public async Task DeleteAsync(int maBacSi, int id)
    {
        var old = (await _repo.GetByBacSiAsync(maBacSi)).FirstOrDefault(c => c.MaLichLamViec == id)
                  ?? throw AppException.NotFound("Không tìm thấy ca làm việc.");
        await KhongAnhHuongLichHenAsync(old, null);
        await _repo.DeleteAsync(id);
        await _audit.WriteAsync("DELETE", "LICH_LAM_VIEC", id.ToString(), truoc: ToModel(old));
    }

    public async Task<List<LichNghiModel>> GetNghiAsync(int maBacSi)
    {
        await BacSiAsync(maBacSi);
        return (await _repo.GetNghiAsync(maBacSi)).Select(ToModel).ToList();
    }

    public async Task<LichNghiModel> CreateNghiAsync(int maBacSi, LichNghiSaveModel m)
    {
        await BacSiAsync(maBacSi);
        var x = new LichNghiBacSi
        {
            MaBacSi = maBacSi, NgayBatDau = m.NgayBatDau!.Value, NgayKetThuc = m.NgayKetThuc!.Value,
            LyDo = TextHelper.Clean(m.LyDo)
        };
        if (x.NgayKetThuc < x.NgayBatDau) throw AppException.BadRequest("Ngày kết thúc phải từ ngày bắt đầu trở đi.");
        if (x.NgayBatDau < DateOnly.FromDateTime(GioViet.Now)) throw AppException.BadRequest("Không đăng ký nghỉ trong quá khứ.");

        var vuong = (await _lichHen.GetSapToiAsync(maBacSi, GioViet.Now))
            .Count(h => DateOnly.FromDateTime(h.ThoiGianBatDau) >= x.NgayBatDau
                        && DateOnly.FromDateTime(h.ThoiGianBatDau) <= x.NgayKetThuc);
        if (vuong > 0)
            throw AppException.Conflict($"Còn {vuong} lịch hẹn trong thời gian nghỉ. Hãy đổi hoặc hủy trước.");

        x.MaLichNghi = await _repo.AddNghiAsync(x);
        await _audit.WriteAsync("CREATE", "LICH_NGHI", x.MaLichNghi.ToString(), sau: ToModel(x));
        return ToModel(x);
    }

    public async Task DeleteNghiAsync(int maBacSi, int id)
    {
        if (!await _repo.DeleteNghiAsync(maBacSi, id)) throw AppException.NotFound("Không tìm thấy lịch nghỉ.");
        await _audit.WriteAsync("DELETE", "LICH_NGHI", id.ToString());
    }

    public async Task<List<KhungGioModel>> GetKhungGioAsync(int maBacSi, DateOnly ngay)
    {
        var bs = await BacSiAsync(maBacSi);
        var result = new List<KhungGioModel>();
        if (!bs.DangHoatDong || await _repo.CoNghiAsync(maBacSi, ngay)) return result;

        var date = ngay.ToDateTime(TimeOnly.MinValue);
        var ban = await _lichHen.GetBanAsync(maBacSi, date, date.AddDays(1));
        var now = GioViet.Now;
        foreach (var ca in (await _repo.GetByBacSiAsync(maBacSi))
                     .Where(c => c.DangHoatDong && c.ThuTrongTuan == GioViet.Thu(date)))
        {
            var buoc = TimeSpan.FromMinutes(ca.SoPhutMoiLuot);
            for (var t = ca.GioBatDau; t + buoc <= ca.GioKetThuc; t += buoc)
            {
                var (dau, cuoi) = (date + t, date + t + buoc);
                result.Add(new KhungGioModel
                {
                    BatDau = dau, KetThuc = cuoi,
                    ConTrong = dau > now && !ban.Any(h => h.ThoiGianBatDau < cuoi && h.ThoiGianKetThuc > dau)
                });
            }
        }
        return result;
    }

    public async Task<DateTime> KiemTraThoiGianAsync(int maBacSi, DateTime batDau, DateTime? ketThuc)
    {
        if (batDau.Kind != DateTimeKind.Unspecified || (ketThuc is { } k && k.Kind != DateTimeKind.Unspecified))
            throw AppException.BadRequest("Gửi giờ Việt Nam, không kèm 'Z' hay múi giờ.");
        if (batDau.Second != 0 || batDau.Millisecond != 0) throw AppException.BadRequest("Thời gian phải tròn phút.");
        if (batDau <= GioViet.Now) throw AppException.BadRequest("Không được đặt lịch trong quá khứ.");

        var bs = await BacSiAsync(maBacSi);
        if (!bs.DangHoatDong) throw AppException.BadRequest("Bác sĩ đã ngừng hoạt động.");

        var gio = batDau.TimeOfDay;
        var ca = (await _repo.GetByBacSiAsync(maBacSi)).FirstOrDefault(c =>
                     c.DangHoatDong && c.ThuTrongTuan == GioViet.Thu(batDau) && gio >= c.GioBatDau && gio < c.GioKetThuc)
                 ?? throw AppException.BadRequest("Bác sĩ không làm việc trong khung giờ đã chọn.");

        var cuoi = ketThuc ?? batDau.AddMinutes(ca.SoPhutMoiLuot);
        var phut = (cuoi - batDau).TotalMinutes;
        if (phut <= 0) throw AppException.BadRequest("Thời gian kết thúc phải sau thời gian bắt đầu.");
        if (cuoi.Date != batDau.Date || cuoi.TimeOfDay > ca.GioKetThuc)
            throw AppException.BadRequest("Lịch hẹn vượt quá giờ kết thúc ca.");
        if ((gio - ca.GioBatDau).TotalMinutes % ca.SoPhutMoiLuot != 0 || phut % ca.SoPhutMoiLuot != 0)
            throw AppException.BadRequest($"Giờ hẹn phải khớp khung {ca.SoPhutMoiLuot} phút của ca.");
        if (await _repo.CoNghiAsync(maBacSi, DateOnly.FromDateTime(batDau)))
            throw AppException.BadRequest("Bác sĩ có lịch nghỉ trong ngày đã chọn.");
        return cuoi;
    }

    // ---------------- private ----------------
    private async Task<BacSi> BacSiAsync(int id)
        => await _bacSi.GetByIdAsync(id) ?? throw AppException.NotFound("Không tìm thấy bác sĩ.");

    private static LichLamViec Build(int maBacSi, int id, LichLamViecSaveModel m)
    {
        var x = new LichLamViec
        {
            MaLichLamViec = id, MaBacSi = maBacSi, ThuTrongTuan = (byte)m.ThuTrongTuan!.Value,
            GioBatDau = m.GioBatDau!.Value.ToTimeSpan(), GioKetThuc = m.GioKetThuc!.Value.ToTimeSpan(),
            SoPhutMoiLuot = (short)m.SoPhutMoiLuot, DangHoatDong = m.DangHoatDong
        };
        if (x.GioKetThuc <= x.GioBatDau) throw AppException.BadRequest("Giờ kết thúc phải sau giờ bắt đầu.");
        if ((x.GioKetThuc - x.GioBatDau).TotalMinutes % x.SoPhutMoiLuot != 0)
            throw AppException.BadRequest("Độ dài ca phải chia hết cho số phút mỗi lượt.");
        return x;
    }

    private static void KiemTraChongCa(LichLamViec x, List<LichLamViec> all)
    {
        if (all.Any(c => c.MaLichLamViec != x.MaLichLamViec && c.ThuTrongTuan == x.ThuTrongTuan
                         && c.GioBatDau < x.GioKetThuc && c.GioKetThuc > x.GioBatDau))
            throw AppException.Conflict("Ca làm việc bị chồng với ca khác.");
    }

    // Không cho sửa/xóa ca nếu lịch hẹn sắp tới trong ca đó không còn hợp lệ
    private async Task KhongAnhHuongLichHenAsync(LichLamViec cu, LichLamViec? moi)
    {
        static bool Chua(LichLamViec c, LichHen h)
            => c.ThuTrongTuan == GioViet.Thu(h.ThoiGianBatDau)
               && h.ThoiGianBatDau.TimeOfDay >= c.GioBatDau && h.ThoiGianKetThuc.TimeOfDay <= c.GioKetThuc;

        var vuong = (await _lichHen.GetSapToiAsync(cu.MaBacSi, GioViet.Now)).Count(h =>
            Chua(cu, h) && !(moi is { DangHoatDong: true } && Chua(moi, h)
                             && (h.ThoiGianBatDau.TimeOfDay - moi.GioBatDau).TotalMinutes % moi.SoPhutMoiLuot == 0
                             && (h.ThoiGianKetThuc - h.ThoiGianBatDau).TotalMinutes % moi.SoPhutMoiLuot == 0));
        if (vuong > 0) throw AppException.Conflict($"Ca này còn {vuong} lịch hẹn. Hãy đổi hoặc hủy trước.");
    }

    private static LichLamViecModel ToModel(LichLamViec x) => new()
    {
        MaLichLamViec = x.MaLichLamViec, MaBacSi = x.MaBacSi, ThuTrongTuan = x.ThuTrongTuan,
        GioBatDau = TimeOnly.FromTimeSpan(x.GioBatDau), GioKetThuc = TimeOnly.FromTimeSpan(x.GioKetThuc),
        SoPhutMoiLuot = x.SoPhutMoiLuot, DangHoatDong = x.DangHoatDong
    };

    private static LichNghiModel ToModel(LichNghiBacSi x) => new()
    {
        MaLichNghi = x.MaLichNghi, MaBacSi = x.MaBacSi, NgayBatDau = x.NgayBatDau,
        NgayKetThuc = x.NgayKetThuc, LyDo = x.LyDo
    };
}
