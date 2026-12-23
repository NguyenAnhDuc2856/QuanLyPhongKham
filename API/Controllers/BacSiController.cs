using BLL.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Model;

namespace API.Controllers;

[Route("api/bac-si")]
public class BacSiController : BaseApiController
{
    private readonly IBacSiBusiness _bs;
    public BacSiController(IBacSiBusiness bs) => _bs = bs;

    /// <summary>Danh sách bác sĩ (mọi người dùng đã đăng nhập đều xem được để đặt lịch).</summary>
    [HttpGet]
    public async Task<ActionResult<ResponseModel<PagedResult<BacSiModel>>>> Search(
        [FromQuery] PagingQuery q, [FromQuery] string? chuyenKhoa, [FromQuery] bool chiDangHoatDong = true)
        => Ok(ResponseModel.Ok(await _bs.SearchAsync(q, chuyenKhoa, chiDangHoatDong)));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ResponseModel<BacSiModel>>> Get(int id)
        => Ok(ResponseModel.Ok(await _bs.GetByIdAsync(id)));

    /// <summary>Cập nhật chuyên khoa, phí khám, chứng chỉ... (bác sĩ được tạo qua POST /api/users với vai trò BAC_SI).</summary>
    [HttpPut("{id:int}")]
    [Authorize(Roles = Role.Admin)]
    public async Task<ActionResult<ResponseModel<BacSiModel>>> Update(int id, [FromBody] BacSiUpdateModel model)
        => Ok(ResponseModel.Ok(await _bs.UpdateAsync(id, model), "Cập nhật thành công."));
}
