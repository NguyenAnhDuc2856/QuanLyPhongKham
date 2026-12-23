using BLL.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Model;

namespace API.Controllers;

[Route("api/benh-nhan")]
public class BenhNhanController : BaseApiController
{
    private readonly IBenhNhanBusiness _bn;
    public BenhNhanController(IBenhNhanBusiness bn) => _bn = bn;

    private const string NhanVienYTe = $"{Role.Admin},{Role.LeTan},{Role.BacSi},{Role.DuocSi}";

    /// <summary>Tìm theo họ tên / mã hồ sơ / SĐT / CCCD / email; sắp xếp (hoTen, ngaySinh, ngayTao); phân trang.</summary>
    [HttpGet]
    [Authorize(Roles = NhanVienYTe)]
    public async Task<ActionResult<ResponseModel<PagedResult<BenhNhanModel>>>> Search([FromQuery] PagingQuery q)
        => Ok(ResponseModel.Ok(await _bn.SearchAsync(q)));

    /// <summary>Bệnh nhân xem hồ sơ của chính mình.</summary>
    [HttpGet("me")]
    [Authorize(Roles = Role.BenhNhan)]
    public async Task<ActionResult<ResponseModel<BenhNhanModel>>> Me()
        => Ok(ResponseModel.Ok(await _bn.GetMineAsync()));

    /// <summary>Nhân viên xem mọi hồ sơ; bệnh nhân chỉ xem hồ sơ của mình (kiểm tra ở BLL).</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ResponseModel<BenhNhanModel>>> Get(int id)
        => Ok(ResponseModel.Ok(await _bn.GetByIdAsync(id)));

    [HttpPost]
    [Authorize(Roles = $"{Role.Admin},{Role.LeTan}")]
    public async Task<ActionResult<ResponseModel<BenhNhanModel>>> Create([FromBody] BenhNhanSaveModel model)
    {
        var created = await _bn.CreateAsync(model);
        return CreatedAtAction(nameof(Get), new { id = created.MaBenhNhan }, ResponseModel.Ok(created, "Tạo hồ sơ bệnh nhân thành công."));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = $"{Role.Admin},{Role.LeTan},{Role.BacSi}")]
    public async Task<ActionResult<ResponseModel<BenhNhanModel>>> Update(int id, [FromBody] BenhNhanSaveModel model)
        => Ok(ResponseModel.Ok(await _bn.UpdateAsync(id, model), "Cập nhật thành công."));

    /// <summary>Xóa mềm hồ sơ.</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = Role.Admin)]
    public async Task<ActionResult<ResponseModel<object?>>> Delete(int id)
    {
        await _bn.DeleteAsync(id);
        return Ok(ResponseModel.Ok<object?>(null, "Đã xóa hồ sơ bệnh nhân."));
    }
}
