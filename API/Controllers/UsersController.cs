using BLL.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Model;

namespace API.Controllers;

/// <summary>Quản lý tài khoản - chỉ Quản trị viên.</summary>
[Route("api/users")]
[Authorize(Roles = Role.Admin)]
public class UsersController : BaseApiController
{
    private readonly IUserBusiness _users;
    public UsersController(IUserBusiness users) => _users = users;

    /// <summary>Tìm kiếm / lọc theo vai trò / sắp xếp (hoTen, tenDangNhap, email, ngayTao) / phân trang.</summary>
    [HttpGet]
    public async Task<ActionResult<ResponseModel<PagedResult<UserModel>>>> Search([FromQuery] PagingQuery q, [FromQuery] string? role)
        => Ok(ResponseModel.Ok(await _users.SearchAsync(q, role)));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ResponseModel<UserModel>>> Get(int id)
        => Ok(ResponseModel.Ok(await _users.GetByIdAsync(id)));

    [HttpPost]
    public async Task<ActionResult<ResponseModel<UserModel>>> Create([FromBody] UserCreateModel model)
    {
        var created = await _users.CreateAsync(model);
        return CreatedAtAction(nameof(Get), new { id = created.MaNguoiDung }, ResponseModel.Ok(created, "Tạo tài khoản thành công."));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ResponseModel<UserModel>>> Update(int id, [FromBody] UserUpdateModel model)
        => Ok(ResponseModel.Ok(await _users.UpdateAsync(id, model), "Cập nhật thành công."));
}
