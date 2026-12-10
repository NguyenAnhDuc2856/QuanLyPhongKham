using BLL.Interfaces;

namespace API.Helper;

public class CurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _accessor;
    public CurrentUser(IHttpContextAccessor accessor) => _accessor = accessor;

    private HttpContext? Ctx => _accessor.HttpContext;

    public int? UserId => int.TryParse(Ctx?.User.FindFirst("sub")?.Value, out var id) ? id : null;
    public string? Username => Ctx?.User.FindFirst("username")?.Value;
    public IReadOnlyList<string> Roles => Ctx?.User.FindAll("role").Select(c => c.Value).ToList() ?? new List<string>();
    public bool IsInRole(string role) => Roles.Contains(role);
    public string? IpAddress => Ctx?.Connection.RemoteIpAddress?.ToString();
    public string? UserAgent => Ctx?.Request.Headers.UserAgent.ToString();
    public string? TraceId => Ctx?.TraceIdentifier;
}
