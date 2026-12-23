using BLL.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Model;

namespace API.Controllers;

[Route("api/audit-logs")]
[Authorize(Roles = Role.Admin)]
public class AuditLogController : BaseApiController
{
    private readonly IAuditLogBusiness _audit;
    public AuditLogController(IAuditLogBusiness audit) => _audit = audit;

    /// <summary>Xem nhật ký: ai làm gì, lúc nào, trên đối tượng nào.</summary>
    [HttpGet]
    public async Task<ActionResult<ResponseModel<PagedResult<AuditLogModel>>>> Search([FromQuery] AuditLogQuery q)
        => Ok(ResponseModel.Ok(await _audit.SearchAsync(q)));
}
