namespace DAL.Helper;

internal static class SqlHelper
{
    /// <summary>Chuỗi LIKE an toàn: escape % _ [ \ (dùng kèm ESCAPE '\').</summary>
    public static string Like(string keyword)
        => "%" + keyword.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_").Replace("[", "\\[") + "%";
}
