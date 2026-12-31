using System.Text.Json;
using BLL.Exceptions;
using BLL.Helper;
using BLL.Interfaces;
using DAL.Interfaces;
using Model;
using Model.Entities;

namespace BLL;

public class KhamBenhBusiness : IKhamBenhBusiness
{
    private enum MucXem { HanhChinh, DuocSi, DayDu }

    private readonly IKhamBenhRepository _repo;
    private readonly ILichHenRepository _lichHen;
    private readonly IDichVuRepository _dichVu;
    private readonly IBenhNhanRepository _benhNhan;
    private readonly IAuditLogBusiness _audit;
    private readonly ICurrentUser _current;

    public KhamBenhBusiness(IKhamBenhRepository repo, ILichHenRepository lichHen, IDichVuRepository dichVu,
        IBenhNhanRepository benhNhan, IAuditLogBusiness audit, ICurrentUser current)
    {
        _repo = repo;
        _lichHen = lichHen;
        _dichVu = dichVu;
        _benhNhan = benhNhan;
        _audit = audit;
        _current = current;
    }

    private int UserId => _current.UserId ?? throw AppException.Unauthorized("Chưa đăng nhập.");
    private bool Co(string role) => _current.IsInRole(role);
    private bool ChiLaBenhNhan => Co(Role.BenhNhan) && !_current.Roles.Any(r => r != Role.BenhNhan);
    private MucXem Muc => Co(Role.BacSi) || ChiLaBenhNhan ? MucXem.DayDu : Co(Role.DuocSi) ? MucXem.DuocSi : MucXem.HanhChinh;

    public async Task<PagedResult<LuotKhamModel>> SearchAsync(LuotKhamQuery q)
    {
        if (q.TuNgay > q.DenNgay) throw AppException.BadRequest("Từ ngày phải trước hoặc bằng đến ngày.");
        if (ChiLaBenhNhan) q.MaBenhNhan = (await HoSoCuaToiAsync()).MaBenhNhan;
        var (items, total) = await _repo.SearchAsync(q, ChiLaBenhNhan);
        await _audit.WriteAsync("VIEW", "LICH_SU_KHAM", maBenhNhan: q.MaBenhNhan);
        return new PagedResult<LuotKhamModel>
        {
            Items = items.Select(Loc).ToList(), Total = total, Page = Math.Max(q.Page, 1), PageSize = q.Take
        };
    }

    public async Task<LuotKhamModel> GetAsync(int id)
    {
        var x = await LayAsync(id);
        if (ChiLaBenhNhan)
        {
            if (x.MaBenhNhan != (await HoSoCuaToiAsync()).MaBenhNhan)
                throw AppException.Forbidden("Bạn chỉ được xem lượt khám của chính mình.");
            if (x.TrangThai != "DA_KY") throw AppException.Forbidden("Lượt khám chưa hoàn thành.");
        }
        // Dược sĩ, lễ tân, admin không xem cận lâm sàng
        if (Muc == MucXem.DayDu) x.ChiDinh = await _repo.GetChiDinhAsync(id);
        await _audit.WriteAsync("VIEW", "LUOT_KHAM", id.ToString(), x.MaBenhNhan);
        return Loc(x);
    }

    public async Task<LuotKhamModel> CreateAsync(LuotKhamCreateModel m)
    {
        var hen = await _lichHen.GetByIdAsync(m.MaLichHen!.Value) ?? throw AppException.NotFound("Không tìm thấy lịch hẹn.");
        await BacSiPhuTrachAsync(hen.MaBacSi);
        if (hen.TrangThai != TrangThaiLichHen.DaDen)
            throw AppException.Conflict($"Chỉ tạo lượt khám từ lịch đã check-in (hiện tại: {hen.TrangThai}).");
        ChuanHoa(m);
        var id = await _repo.TaoAsync(hen.MaLichHen, m, UserId)
                 ?? throw AppException.Conflict("Lịch hẹn vừa được thay đổi. Vui lòng tải lại.");
        await _audit.WriteAsync("CREATE", "LUOT_KHAM", id.ToString(), hen.MaBenhNhan);
        return await LayAsync(id);
    }

    public async Task<LuotKhamModel> UpdateAsync(int id, LuotKhamSaveModel m)
    {
        var x = await CuaToiAsync(id);
        ChuanHoa(m);
        KiemTra(await _repo.CapNhatAsync(id, m));
        await _audit.WriteAsync("UPDATE", "LUOT_KHAM", id.ToString(), x.MaBenhNhan);
        return await LayAsync(id);
    }

    public async Task<LuotKhamModel> HoanThanhAsync(int id)
    {
        var x = await CuaToiAsync(id);
        if (string.IsNullOrWhiteSpace(x.TrieuChung) || string.IsNullOrWhiteSpace(x.ChanDoan) || string.IsNullOrWhiteSpace(x.KetLuan))
            throw AppException.BadRequest("Cần có triệu chứng, chẩn đoán và kết luận trước khi hoàn thành.");
        KiemTra(await _repo.HoanThanhAsync(id, UserId));
        await _audit.WriteAsync("HOAN_THANH", "LUOT_KHAM", id.ToString(), x.MaBenhNhan);
        return await LayAsync(id);
    }

    public async Task MoLaiAsync(int id, LyDoModel m)
    {
        if (string.IsNullOrWhiteSpace(m.LyDo)) throw AppException.BadRequest("Lý do mở lại là bắt buộc.");
        var x = await LayAsync(id);
        if (!Co(Role.Admin)) await BacSiPhuTrachAsync(x.MaBacSi);
        x.ChiDinh = await _repo.GetChiDinhAsync(id);
        KiemTra(await _repo.MoLaiAsync(id, m.LyDo.Trim(), JsonSerializer.Serialize(x), UserId));
        await _audit.WriteAsync("MO_LAI", "LUOT_KHAM", id.ToString(), x.MaBenhNhan, sau: new { m.LyDo });
    }

    public async Task<List<LichSuLuotKhamModel>> GetLichSuAsync(int id)
    {
        await LayAsync(id);
        return await _repo.GetLichSuAsync(id);
    }

    public async Task<ChiDinhModel> ThemChiDinhAsync(int maLuotKham, ChiDinhCreateModel m)
    {
        var x = await CuaToiAsync(maLuotKham);
        var dv = await _dichVu.GetAsync(m.MaDichVu!.Value) ?? throw AppException.NotFound("Không tìm thấy dịch vụ.");
        if (!dv.DangApDung) throw AppException.BadRequest("Dịch vụ đã ngừng áp dụng.");
        if (dv.LoaiDichVu == "Khám bệnh") throw AppException.BadRequest("Dịch vụ khám bệnh không phải cận lâm sàng.");
        var (kq, id) = await _repo.ThemChiDinhAsync(maLuotKham, dv.MaDichVu, UserId);
        KiemTra(kq);
        await _audit.WriteAsync("CREATE", "CHI_DINH", id.ToString(), x.MaBenhNhan);
        return (await _repo.GetChiDinhByIdAsync(id))!;
    }

    public async Task HuyChiDinhAsync(int maChiDinh)
    {
        var cd = await ChiDinhAsync(maChiDinh);
        var x = await CuaToiAsync(cd.MaLuotKham);
        if (cd.TrangThai is not ("DA_CHI_DINH" or "DANG_THUC_HIEN"))
            throw AppException.Conflict($"Không thể hủy chỉ định ở trạng thái {cd.TrangThai}.");
        KiemTra(await _repo.DoiChiDinhAsync(cd.MaLuotKham, maChiDinh, cd.TrangThai, "DA_HUY"));
        await _audit.WriteAsync("HUY", "CHI_DINH", maChiDinh.ToString(), x.MaBenhNhan);
    }

    public async Task ThucHienAsync(int maChiDinh)
    {
        var cd = await ChiDinhAsync(maChiDinh);
        if (cd.TrangThai != "DA_CHI_DINH") throw AppException.Conflict($"Chỉ định đang ở trạng thái {cd.TrangThai}.");
        KiemTra(await _repo.DoiChiDinhAsync(cd.MaLuotKham, maChiDinh, "DA_CHI_DINH", "DANG_THUC_HIEN"));
        await _audit.WriteAsync("THUC_HIEN", "CHI_DINH", maChiDinh.ToString());
    }

    public async Task NhapKetQuaAsync(int maChiDinh, NhapKetQuaModel m)
    {
        var cd = await ChiDinhAsync(maChiDinh);
        if (cd.TrangThai == "DA_HUY") throw AppException.Conflict("Chỉ định đã hủy.");
        if (m.KetQua.Any(k => k is null || string.IsNullOrWhiteSpace(k.TenChiTieu) || string.IsNullOrWhiteSpace(k.KetQua)))
            throw AppException.BadRequest("Mỗi kết quả phải có tên chỉ tiêu và giá trị.");

        string? truoc = null;
        if (cd.TrangThai == "DA_CO_KET_QUA")
        {
            if (string.IsNullOrWhiteSpace(m.LyDo)) throw AppException.BadRequest("Sửa kết quả phải có lý do.");
            truoc = JsonSerializer.Serialize((await _repo.GetChiDinhAsync(cd.MaLuotKham)).First(c => c.MaChiDinh == maChiDinh));
        }
        KiemTra(await _repo.NhapKetQuaAsync(cd.MaLuotKham, maChiDinh, cd.TrangThai, m.KetQua,
            TextHelper.Clean(m.LyDo), truoc, UserId));
        var x = await LayAsync(cd.MaLuotKham);
        await _audit.WriteAsync("NHAP_KET_QUA", "CHI_DINH", maChiDinh.ToString(), x.MaBenhNhan);
    }

    public async Task<HoSoYTeModel> GetHoSoAsync(int maBenhNhan)
    {
        var bn = await _benhNhan.GetByIdAsync(maBenhNhan) ?? throw AppException.NotFound("Không tìm thấy bệnh nhân.");
        if (ChiLaBenhNhan && bn.MaNguoiDung != UserId) throw AppException.Forbidden("Bạn chỉ được xem hồ sơ của mình.");
        await _audit.WriteAsync("VIEW", "HO_SO_Y_TE", maBenhNhan.ToString(), maBenhNhan);
        var full = Muc == MucXem.DayDu;
        return new HoSoYTeModel
        {
            MaBenhNhan = bn.MaBenhNhan, HoTen = bn.HoTen, NhomMau = bn.NhomMau,
            TienSuBenh = full ? bn.TienSuBenh : null, DiUng = bn.DiUng, BenhManTinh = bn.BenhManTinh
        };
    }

    public async Task<HoSoYTeModel> UpdateHoSoAsync(int maBenhNhan, HoSoYTeModel m)
    {
        var bn = await _benhNhan.GetByIdAsync(maBenhNhan) ?? throw AppException.NotFound("Không tìm thấy bệnh nhân.");
        bn.NhomMau = TextHelper.Clean(m.NhomMau)?.ToUpperInvariant();
        bn.TienSuBenh = TextHelper.Clean(m.TienSuBenh);
        bn.DiUng = TextHelper.Clean(m.DiUng);
        bn.BenhManTinh = TextHelper.Clean(m.BenhManTinh);
        bn.NgayCapNhat = DateTime.UtcNow;
        if (!await _benhNhan.UpdateAsync(bn, bn.RowVersion))
            throw AppException.Conflict("Hồ sơ vừa được người khác thay đổi. Vui lòng thử lại.");
        await _audit.WriteAsync("UPDATE", "HO_SO_Y_TE", maBenhNhan.ToString(), maBenhNhan);
        return await GetHoSoAsync(maBenhNhan);
    }

    // ---------------- private ----------------
    private async Task<LuotKhamModel> LayAsync(int id)
        => await _repo.GetAsync(id) ?? throw AppException.NotFound("Không tìm thấy lượt khám.");

    private async Task<ChiDinhModel> ChiDinhAsync(int id)
        => await _repo.GetChiDinhByIdAsync(id) ?? throw AppException.NotFound("Không tìm thấy chỉ định.");

    private async Task<BenhNhan> HoSoCuaToiAsync()
        => await _benhNhan.GetByUserIdAsync(UserId)
           ?? throw AppException.Forbidden("Tài khoản chưa được liên kết với hồ sơ bệnh nhân.");

    private async Task BacSiPhuTrachAsync(int maBacSi)
    {
        if (!Co(Role.BacSi) || await _lichHen.GetMaBacSiByUserAsync(UserId) != maBacSi)
            throw AppException.Forbidden("Chỉ bác sĩ phụ trách lượt khám được thực hiện.");
    }

    private async Task<LuotKhamModel> CuaToiAsync(int id)
    {
        var x = await LayAsync(id);
        await BacSiPhuTrachAsync(x.MaBacSi);
        if (x.TrangThai == "DA_KY") throw AppException.Conflict("Lượt khám đã khóa. Hãy mở lại (có lý do) trước khi sửa.");
        return x;
    }

    private static void KiemTra(KetQuaGhi kq)
    {
        if (kq == KetQuaGhi.ThanhCong) return;
        if (kq == KetQuaGhi.KhongTimThay) throw AppException.NotFound("Không tìm thấy lượt khám.");
        throw AppException.Conflict(kq switch
        {
            KetQuaGhi.TrungChiDinh => "Dịch vụ này đã được chỉ định.",
            KetQuaGhi.ConChiDinhCho => "Còn chỉ định chưa có kết quả. Hãy nhập kết quả hoặc hủy.",
            _ => "Trạng thái hiện tại không cho phép thao tác này."
        });
    }

    private static void ChuanHoa(LuotKhamSaveModel m)
    {
        if (m.NgayTaiKham is { } d && d <= DateOnly.FromDateTime(GioViet.Now))
            throw AppException.BadRequest("Ngày tái khám phải sau hôm nay.");
        m.TrieuChung = TextHelper.Clean(m.TrieuChung);
        m.ChanDoan = TextHelper.Clean(m.ChanDoan);
        m.KetLuan = TextHelper.Clean(m.KetLuan);
    }

    // Che nội dung chuyên môn theo vai trò
    private LuotKhamModel Loc(LuotKhamModel x)
    {
        var muc = Muc;
        if (muc == MucXem.DayDu) return x;
        x.TrieuChung = x.TienSuKham = x.HuyetAp = x.KetLuan = null;
        x.NhietDo = x.CanNang = x.ChieuCao = null;
        x.NhipTim = null;
        x.ChiDinh = null;
        if (muc == MucXem.HanhChinh) x.ChanDoan = x.MaIcd = x.HuongDieuTri = null;
        return x;
    }
}
