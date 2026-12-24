namespace BLL.Helper;

/// <summary>Lịch hẹn lưu theo giờ Việt Nam (UTC+7, không có giờ mùa hè).</summary>
public static class GioViet
{
    public static DateTime Now => DateTime.SpecifyKind(DateTime.UtcNow.AddHours(7), DateTimeKind.Unspecified);

    /// <summary>1 = Thứ Hai ... 7 = Chủ nhật.</summary>
    public static int Thu(DateTime d) => ((int)d.DayOfWeek + 6) % 7 + 1;
}
