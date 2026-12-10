namespace BLL.Interfaces;

/// <summary>Thông tin người dùng/request hiện tại (API hiện thực bằng HttpContext).</summary>
public interface ICurrentUser
{
    int? UserId { get; }
    string? Username { get; }
    IReadOnlyList<string> Roles { get; }
    bool IsInRole(string role);
    string? IpAddress { get; }
    string? UserAgent { get; }
    string? TraceId { get; }
}
