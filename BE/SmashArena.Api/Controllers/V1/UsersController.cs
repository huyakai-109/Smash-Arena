using Asp.Versioning;
using AutoMapper;
using SmashArena.Api.Models.Requests.Users;
using SmashArena.Api.Models.Responses.Base;
using SmashArena.Api.Models.Responses.Users;
using SmashArena.BusinessLogic.Dtos.Users;
using SmashArena.BusinessLogic.Services;
using SmashArena.BusinessLogic.Storage;
using SmashArena.Common.Constants;
using SmashArena.Common.Constants.Messages;
using SmashArena.Common.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;

namespace SmashArena.Api.Controllers.V1
{
    // Account administration. Listing needs ViewUsers; every change needs ManageUsers.
    [ApiVersion("1.0")]
    [Route("api/v{version:apiVersion}/users")]
    public class UsersController(
        ILogger<UsersController> logger,
        IMapper mapper,
        IUserService userService,
        IStorageService storageService) : BaseController(logger, mapper)
    {
        [HttpGet]
        [Route("")]
        [Authorize(Policy = Permissions.Users.ViewUsers)]
        [ProducesResponseType(typeof(PaginationResultRes<List<UserAdminRes>>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetList([FromQuery] UserSearchReq request, CancellationToken cancellationToken)
        {
            var response = new PaginationResultRes<List<UserAdminRes>>();

            try
            {
                var page = await userService.Search(Mapper.Map<UserSearchDto>(request), cancellationToken);
                response.Success = true;
                response.Result = Mapper.Map<List<UserAdminRes>>(page.Items);
                response.Pagination = ToPaginationRes(page);
                return Ok(response);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Get user list failed");
                return InternalServerError(response, UserControllerMS.GetList.Exception);
            }
        }

        [HttpGet]
        [Route("{id:long}")]
        [Authorize(Policy = Permissions.Users.ViewUsers)]
        [ProducesResponseType(typeof(ResultRes<UserAdminRes>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetDetail([FromRoute] long id)
        {
            var response = new ResultRes<UserAdminRes>();

            try
            {
                var (errorCode, user) = await userService.GetDetail(id);
                if (!string.IsNullOrEmpty(errorCode))
                {
                    return BusinessFailure(response, errorCode);
                }

                response.Success = true;
                response.Result = Mapper.Map<UserAdminRes>(user);
                return Ok(response);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Get user {Id} failed", id);
                return InternalServerError(response, UserControllerMS.Get.Exception);
            }
        }

        // The temporary password is in this response only; it is never logged.
        [HttpPost]
        [Route("")]
        [Authorize(Policy = Permissions.Users.ManageUsers)]
        [ProducesResponseType(typeof(ResultRes<UserCreatedRes>), StatusCodes.Status200OK)]
        public async Task<IActionResult> Create(UserCreateReq request)
        {
            var response = new ResultRes<UserCreatedRes>();

            try
            {
                var (errorCode, result) = await userService.Create(Mapper.Map<UserCreateReqDto>(request));
                if (!string.IsNullOrEmpty(errorCode))
                {
                    return BusinessFailure(response, errorCode);
                }

                response.Success = true;
                response.Result = Mapper.Map<UserCreatedRes>(result);
                return Ok(response);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Create user failed");
                return InternalServerError(response, UserControllerMS.Create.Exception);
            }
        }

        [HttpPut]
        [Route("{id:long}/role")]
        [Authorize(Policy = Permissions.Users.ManageUsers)]
        [ProducesResponseType(typeof(ResultRes<UserAdminRes>), StatusCodes.Status200OK)]
        public Task<IActionResult> ChangeRole([FromRoute] long id, UserChangeRoleReq request) =>
            RunUserChange(() => userService.ChangeRole(id, request.Role), UserControllerMS.ChangeRole.Exception, "Change role of user {Id} failed", id);

        [HttpPut]
        [Route("{id:long}/deactivate")]
        [Authorize(Policy = Permissions.Users.ManageUsers)]
        [ProducesResponseType(typeof(ResultRes<UserAdminRes>), StatusCodes.Status200OK)]
        public Task<IActionResult> Deactivate([FromRoute] long id) =>
            RunUserChange(() => userService.Deactivate(id, User.Claims.GetUserId()), UserControllerMS.Deactivate.Exception, "Deactivate user {Id} failed", id);

        [HttpPut]
        [Route("{id:long}/activate")]
        [Authorize(Policy = Permissions.Users.ManageUsers)]
        [ProducesResponseType(typeof(ResultRes<UserAdminRes>), StatusCodes.Status200OK)]
        public Task<IActionResult> Activate([FromRoute] long id) =>
            RunUserChange(() => userService.Activate(id), UserControllerMS.Activate.Exception, "Activate user {Id} failed", id);

        [HttpPut]
        [Route("{id:long}/unlock")]
        [Authorize(Policy = Permissions.Users.ManageUsers)]
        [ProducesResponseType(typeof(ResultRes<UserAdminRes>), StatusCodes.Status200OK)]
        public Task<IActionResult> Unlock([FromRoute] long id) =>
            RunUserChange(() => userService.Unlock(id), UserControllerMS.Unlock.Exception, "Unlock user {Id} failed", id);

        [HttpPost]
        [Route("{id:long}/password-reset")]
        [Authorize(Policy = Permissions.Users.ManageUsers)]
        [ProducesResponseType(typeof(ResultRes<PasswordResetRes>), StatusCodes.Status200OK)]
        public async Task<IActionResult> ResetPassword([FromRoute] long id)
        {
            var response = new ResultRes<PasswordResetRes>();

            try
            {
                var (errorCode, temporaryPassword) = await userService.ResetPassword(id);
                if (!string.IsNullOrEmpty(errorCode))
                {
                    return BusinessFailure(response, errorCode);
                }

                response.Success = true;
                response.Result = new PasswordResetRes { TemporaryPassword = temporaryPassword! };
                return Ok(response);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Reset password of user {Id} failed", id);
                return InternalServerError(response, UserControllerMS.ResetPassword.Exception);
            }
        }

        [HttpDelete]
        [Route("{id:long}/avatar")]
        [Authorize(Policy = Permissions.Users.ManageUsers)]
        [ProducesResponseType(typeof(ExecutionRes), StatusCodes.Status200OK)]
        public async Task<IActionResult> RemoveAvatar([FromRoute] long id)
        {
            var response = new ExecutionRes();

            try
            {
                var errorCode = await userService.RemoveAvatar(id);
                if (!string.IsNullOrEmpty(errorCode))
                {
                    return BusinessFailure(response, errorCode);
                }

                response.Success = true;
                return Ok(response);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Remove avatar of user {Id} failed", id);
                return InternalServerError(response, UserControllerMS.RemoveAvatar.Exception);
            }
        }

        // Private bucket, streamed through this authenticated endpoint (never a public
        // or presigned MinIO URL). The key's stem is the ETag, so an unchanged avatar
        // is not downloaded again. Any signed-in user may view avatars.
        [HttpGet]
        [Route("{id:long}/avatar")]
        public async Task<IActionResult> GetAvatar([FromRoute] long id, CancellationToken cancellationToken)
        {
            var response = new ExecutionRes();

            try
            {
                var (errorCode, objectKey) = await userService.GetAvatarObjectKey(id);
                if (!string.IsNullOrEmpty(errorCode))
                {
                    return BusinessFailure(response, errorCode);
                }

                var version = AvatarKeyHelper.ExtractVersion(objectKey);
                SetAvatarHeaders(version);

                if (!string.IsNullOrEmpty(version) && Request.Headers[HeaderNames.IfNoneMatch].ToString() == $"\"{version}\"")
                {
                    return StatusCode(StatusCodes.Status304NotModified);
                }

                var (success, _, content, contentType, _) = await storageService.GetObject(objectKey!, cancellationToken);
                if (!success || content == null)
                {
                    return BusinessFailure(response, UserControllerMS.Avatar.NotFound);
                }

                return File(content, contentType ?? "application/octet-stream");
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Get avatar of user {Id} failed", id);
                return InternalServerError(response, UserControllerMS.Avatar.Exception);
            }
        }

        private async Task<IActionResult> RunUserChange(
            Func<Task<(string ErrorCode, UserAdminResDto? User)>> change, string exceptionCode, string logMessage, long id)
        {
            var response = new ResultRes<UserAdminRes>();

            try
            {
                var (errorCode, user) = await change();
                if (!string.IsNullOrEmpty(errorCode))
                {
                    return BusinessFailure(response, errorCode);
                }

                response.Success = true;
                response.Result = Mapper.Map<UserAdminRes>(user);
                return Ok(response);
            }
            catch (Exception ex)
            {
#pragma warning disable CA2254 // the template is a constant passed by each action
                Logger.LogError(ex, logMessage, id);
#pragma warning restore CA2254
                return InternalServerError(response, exceptionCode);
            }
        }

        private void SetAvatarHeaders(string? version)
        {
            Response.Headers[HeaderNames.XContentTypeOptions] = "nosniff";
            Response.Headers[HeaderNames.ContentSecurityPolicy] = "default-src 'none'; sandbox";
            Response.Headers[HeaderNames.ContentDisposition] = "inline";

            if (!string.IsNullOrEmpty(version))
            {
                Response.Headers.CacheControl = "private, max-age=31536000, immutable";
                Response.Headers[HeaderNames.ETag] = $"\"{version}\"";
            }
            else
            {
                Response.Headers.CacheControl = "no-cache";
            }
        }
    }
}
