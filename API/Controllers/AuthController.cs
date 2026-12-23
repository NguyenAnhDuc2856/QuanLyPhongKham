using BLL.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Model;

namespace API.Controllers;

[Route("api/auth")]
public class AuthController : BaseApiController
{
    private readonly IAuthBusiness _auth;
    public AuthController(IAuthBusiness auth) => _auth = auth;

    /// <summary>Đăng nhập, trả về access token (JWT) + refresh token.</summary>
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<ResponseModel<AuthenticateModel>>> Login([FromBody] LoginModel model)
        => Ok(ResponseModel.Ok(await _auth.LoginAsync(model), "Đăng nhập thành công."));

    /// <summary>Đổi refresh token lấy cặp token mới (xoay vòng).</summary>
    [AllowAnonymous]
    [HttpPost("refresh")]
    public async Task<ActionResult<ResponseModel<AuthenticateModel>>> Refresh([FromBody] RefreshTokenModel model)
        => Ok(ResponseModel.Ok(await _auth.RefreshAsync(model.RefreshToken)));

    /// <summary>Đăng xuất: thu hồi refresh token.</summary>
    [HttpPost("logout")]
    public async Task<ActionResult<ResponseModel<object?>>> Logout([FromBody] RefreshTokenModel model)
    {
        await _auth.LogoutAsync(model.RefreshToken);
        return Ok(ResponseModel.Ok<object?>(null, "Đã đăng xuất."));
    }

    /// <summary>Thông tin tài khoản đang đăng nhập.</summary>
    [HttpGet("me")]
    public async Task<ActionResult<ResponseModel<UserModel>>> Me()
        => Ok(ResponseModel.Ok(await _auth.GetMeAsync()));

    [HttpPost("change-password")]
    public async Task<ActionResult<ResponseModel<object?>>> ChangePassword([FromBody] ChangePasswordModel model)
    {
        await _auth.ChangePasswordAsync(model);
        return Ok(ResponseModel.Ok<object?>(null, "Đổi mật khẩu thành công. Vui lòng đăng nhập lại."));
    }
}
