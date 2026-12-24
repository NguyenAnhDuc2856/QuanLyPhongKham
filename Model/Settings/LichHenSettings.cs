namespace Model.Settings;

public class LichHenSettings
{
    /// <summary>true: chỉ check-in trong ngày hẹn, chỉ đánh vắng sau giờ hẹn. Tắt khi demo/test.</summary>
    public bool KiemTraThoiDiem { get; set; } = true;
    public int NhacTruocGio { get; set; } = 24;
    public int ChuKyQuetGiay { get; set; } = 60;
}
