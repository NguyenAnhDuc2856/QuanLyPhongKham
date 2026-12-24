using Model;

namespace BLL.Interfaces;

public interface IThongBaoSender
{
    Task GuiAsync(string kenh, string nguoiNhan, string? tieuDe, string noiDung);
}

public interface INhacLichBusiness
{
    Task<KetQuaNhacLich> ChayAsync(int? truocGio = null);
}
