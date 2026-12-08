

using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SchoolPilot.Common.Enums;
using SchoolPilot.Infrastructure.Commands.Users;

namespace SchoolPilot.Api.Controllers.StandAlone
{
    [ApiVersion((int)ApiVersions.v2)]
    [Route("api/{version}/auth")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly IMediator _mediator;

        public AuthController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpPost("login")]
        public async Task<IActionResult> LoginAsync([FromBody] LoginUser.Request query)
        {
            var result = await _mediator.Send(query);

            if (!result.Success)
                return Unauthorized(result.Message);

            Response.Cookies.Append("refreshToken", result.RefreshToken, 
                new CookieOptions
                {
                    HttpOnly = true,
                    Secure = true,               
                    SameSite = SameSiteMode.None,
                    Expires = DateTime.UtcNow.AddDays(30),
                    Path = "/"
                }
            );

            return Ok(new
            {
                result.AccessToken,
                result.TokenType,
                result.ExpiresIn
            });
        }

        [HttpPost("refresh")]
        [AllowAnonymous]
        public async Task<IActionResult> RefreshAsync()
        {
            var refreshToken = Request.Cookies["refreshToken"];
            if (string.IsNullOrEmpty(refreshToken))
                return Unauthorized();

            var result = await _mediator.Send(
                new RefreshUserToken.Request { RefreshToken = refreshToken }
            );

            if (!result.Success)
                return Unauthorized();

            Response.Cookies.Append("refreshToken", result.RefreshToken,
                new CookieOptions
                {
                    HttpOnly = true,
                    Secure = true,
                    SameSite = SameSiteMode.None,
                    Expires = DateTime.UtcNow.AddDays(30),
                    Path = "/"
                }
            );

            return Ok(new
            {
                result.AccessToken,
                result.ExpiresIn
            });
        }

        [HttpPost("otp/send")]
        [AllowAnonymous]
        public async Task<IActionResult> SendOtpAsync([FromBody] SendOtp.Request request)
        {
            var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
            request.RequestedFromIp = ip;

            var result = await _mediator.Send(request);

            if (!result.Success)
                return StatusCode((int)result.Status, new { message = result.Message });

            return Ok(new { message = result.Message });
        }

        [HttpPost("otp/verify")]
        [AllowAnonymous]
        public async Task<IActionResult> VerifyOtpAsync([FromBody] VerifyOtp.Request request)
        {
            var result = await _mediator.Send(request);

            if (!result.Success)
                return StatusCode((int)result.Status, new { message = result.Message });

            return Ok(new
            {
                message = result.Message,
                resetToken = result.ResetToken,
                expiresAt = result.ResetTokenExpiresAt
            });
        }

        [HttpPost("password/change")]
        [AllowAnonymous]            
        public async Task<IActionResult> ChangePasswordAsync([FromBody] ChangePassword.Request request)
        {
            var result = await _mediator.Send(request);

            if (!result.Success)
                return StatusCode((int)result.Status, new { message = result.Message });

            Response.Cookies.Delete("refreshToken", new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.None,
                Path = "/"
            });

            return Ok(new { message = result.Message });
        }
    }
}
