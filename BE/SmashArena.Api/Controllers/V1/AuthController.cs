using Asp.Versioning;
using AutoMapper;
using SmashArena.Api.Models.Requests.Auth;
using SmashArena.Api.Models.Responses.Auth;
using SmashArena.Api.Models.Responses.Base;
using SmashArena.BusinessLogic.Services;
using SmashArena.Common.Constants.Messages;
using SmashArena.Common.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SmashArena.Api.Controllers.V1
{
    // Access token in the response body (the client keeps it in memory only);
    // refresh token in an HttpOnly, SameSite=Strict cookie scoped to this route.
    [ApiVersion("1.0")]
    [Route("api/v{version:apiVersion}/auth")]
    public class AuthController(
        ILogger<AuthController> logger,
        IMapper mapper,
        IAuthService authService,
        IWebHostEnvironment environment) : BaseController(logger, mapper)
    {
        private const string RefreshTokenCookieName = "refreshToken";
        private const string RefreshTokenCookiePath = "/api/v1/auth";

        [HttpPost]
        [Route("login")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(ResultRes<LoginRes>), StatusCodes.Status200OK)]
        public async Task<IActionResult> Login(LoginReq request)
        {
            var response = new ResultRes<LoginRes>();

            try
            {
                var result = await authService.Login(request.DeviceGuid, request.Username, request.Password);
                if (result.Success)
                {
                    SetRefreshTokenCookie(result.RefreshToken!, result.RefreshTokenExpiresAt);
                    response.Success = true;
                    response.Result = Mapper.Map<LoginRes>(result);
                    return Ok(response);
                }

                var errorCode = result switch
                {
                    { PasswordChangeRequired: true } => AuthControllerMS.Login.PasswordChangeRequired,
                    { IsLockedOut: true } => AuthControllerMS.Login.LockedOut,
                    { WillBeLockedOut: true } => AuthControllerMS.Login.WillBeLockedOut,
                    _ => AuthControllerMS.Login.InvalidCredential,
                };

                return BusinessFailure(response, errorCode);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Login failed");
                return InternalServerError(response, AuthControllerMS.Login.Exception);
            }
        }

        [HttpPut]
        [Route("refresh")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(ResultRes<RefreshTokenRes>), StatusCodes.Status200OK)]
        public async Task<IActionResult> RefreshToken(RefreshTokenReq request)
        {
            var response = new ResultRes<RefreshTokenRes>();

            try
            {
                var refreshTokenCookie = Request.Cookies[RefreshTokenCookieName];
                if (string.IsNullOrEmpty(refreshTokenCookie))
                {
                    return BusinessFailure(response, AuthControllerMS.Refresh.InvalidToken);
                }

                var result = await authService.RefreshToken(request.DeviceGuid, request.Token, refreshTokenCookie);
                if (!result.Success)
                {
                    return BusinessFailure(response, AuthControllerMS.Refresh.InvalidToken);
                }

                SetRefreshTokenCookie(result.RefreshToken!, result.RefreshTokenExpiresAt);
                response.Success = true;
                response.Result = Mapper.Map<RefreshTokenRes>(result);
                return Ok(response);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Refresh token failed");
                return InternalServerError(response, AuthControllerMS.Refresh.Exception);
            }
        }

        [HttpPost]
        [Route("logout")]
        [ProducesResponseType(typeof(ExecutionRes), StatusCodes.Status200OK)]
        public async Task<IActionResult> Logout(LogoutReq request)
        {
            var response = new ExecutionRes();

            try
            {
                await authService.Logout(User.Claims.GetUserId(), request.DeviceGuid);
                Response.Cookies.Delete(RefreshTokenCookieName, new CookieOptions { Path = RefreshTokenCookiePath });
                response.Success = true;
                return Ok(response);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Logout failed");
                return InternalServerError(response, AuthControllerMS.Logout.Exception);
            }
        }

        [HttpPost]
        [Route("password/change-required")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(ExecutionRes), StatusCodes.Status200OK)]
        public async Task<IActionResult> ChangeRequiredPassword(ChangeRequiredPasswordReq request)
        {
            var response = new ExecutionRes();

            try
            {
                var errorCode = await authService.ChangeRequiredPassword(request.UserName, request.CurrentPassword, request.NewPassword);
                if (!string.IsNullOrEmpty(errorCode))
                {
                    return BusinessFailure(response, errorCode);
                }

                response.Success = true;
                return Ok(response);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Change required password failed");
                return InternalServerError(response, AuthControllerMS.ChangeRequired.Exception);
            }
        }

        // 200 when the access token is valid; 401 otherwise.
        [HttpGet]
        [Route("check")]
        public IActionResult Check() => Ok();

        private void SetRefreshTokenCookie(string refreshToken, DateTimeOffset expires)
        {
            Response.Cookies.Append(RefreshTokenCookieName, refreshToken, new CookieOptions
            {
                HttpOnly = true,
                Secure = !environment.IsDevelopment(),
                SameSite = SameSiteMode.Strict,
                Path = RefreshTokenCookiePath,
                Expires = expires,
            });
        }
    }
}
