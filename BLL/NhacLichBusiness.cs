using BLL.Helper;
using BLL.Interfaces;
using DAL.Interfaces;
using Microsoft.Extensions.Options;
using Model;
using Model.Settings;

namespace BLL;

public class NhacLichBusiness : INhacLichBusiness
{
    // Tránh worker và API chạy tay gửi trùng (đủ cho 1 instance API)
    private static readonly SemaphoreSlim Khoa = new(1, 1);

    private readonly IThongBaoRepository _repo;
    private readonly IThongBaoSender _sender;
    private readonly LichHenSettings _cfg;

    public NhacLichBusiness(IThongBaoRepository repo, IThongBaoSender sender, IOptions<LichHenSettings> cfg)
    {
        _repo = repo;
        _sender = sender;
        _cfg = cfg.Value;
    }

    public async Task<KetQuaNhacLich> ChayAsync(int? truocGio = null)
    {
        await Khoa.WaitAsync();
        try
        {
            var now = GioViet.Now;
            var gio = Math.Clamp(truocGio ?? _cfg.NhacTruocGio, 1, 24 * 365);
            var kq = new KetQuaNhacLich { SoNhacTaoMoi = await _repo.TaoNhacLichAsync(now, now.AddHours(gio)) };

            foreach (var n in await _repo.GetCanGuiAsync())
            {
                try
                {
                    await _sender.GuiAsync(n.KenhGui, n.NguoiNhan ?? "", n.TieuDe, n.NoiDung);
                    await _repo.DanhDauDaGuiAsync(n.MaThongBao);
                    kq.DaGui++;
                }
                catch (Exception ex)
                {
                    await _repo.DanhDauLoiAsync(n.MaThongBao, ex.Message);
                    kq.GuiLoi++;
                }
            }
            return kq;
        }
        finally { Khoa.Release(); }
    }
}
