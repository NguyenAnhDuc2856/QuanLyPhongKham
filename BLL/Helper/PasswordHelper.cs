namespace BLL.Helper;

public static class PasswordHelper
{
    public static string Hash(string password) => BCrypt.Net.BCrypt.HashPassword(password, 11);

    public static bool Verify(string password, string hash)
    {
        try { return BCrypt.Net.BCrypt.Verify(password, hash); }
        catch { return false; }
    }

    /// <summary>Tối thiểu 8 ký tự, có chữ hoa, chữ thường và chữ số.</summary>
    public static bool IsStrong(string? p)
        => !string.IsNullOrEmpty(p) && p.Length >= 8
           && p.Any(char.IsUpper) && p.Any(char.IsLower) && p.Any(char.IsDigit);

    public const string PolicyMessage = "Mật khẩu tối thiểu 8 ký tự, gồm chữ hoa, chữ thường và chữ số.";
}
