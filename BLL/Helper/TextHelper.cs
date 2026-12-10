namespace BLL.Helper;

internal static class TextHelper
{
    public static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
    public static string? Cut(string? s, int max) => s == null ? null : (s.Length <= max ? s : s[..max]);
}
