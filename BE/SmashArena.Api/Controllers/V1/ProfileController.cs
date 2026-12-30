using Asp.Versioning;
using AutoMapper;
using SmashArena.Api.Models.Requests.Profile;
using SmashArena.Api.Models.Responses.Base;
using SmashArena.Api.Models.Responses.Profile;
using SmashArena.BusinessLogic.Services;
using SmashArena.Common.Constants;
using SmashArena.Common.Constants.Messages;
using SmashArena.Common.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SmashArena.Api.Controllers.V1
{
    // Every action acts on the caller's own row: the user id always comes from the
    // token, never from the route, so nobody can read or edit another profile.
    [ApiVersion("1.0")]
    [Route("api/v{version:apiVersion}/me")]
    public class ProfileController(
        ILogger<ProfileController> logger,
        IMapper mapper,
        IProfileService profileService) : BaseController(logger, mapper)
    {
        [HttpGet]
        [Route("")]
        [Authorize]
        [ProducesResponseType(typeof(ResultRes<MeRes>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetMe()
        {
            var response = new ResultRes<MeRes>();

            try
            {
                var userId = this.User.Claims.GetUserId();

                var (errorCode, me) = await profileService.GetMe(userId);
                if (!string.IsNullOrEmpty(errorCode))
                {
                    return BusinessFailure(response, errorCode);
                }

                response.Success = true;
                response.Result = Mapper.Map<MeRes>(me);
                return Ok(response);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Get own profile failed");
                return InternalServerError(response, ProfileControllerMS.Get.Exception);
            }
        }

        [HttpPut]
        [Route("")]
        [Authorize]
        [ProducesResponseType(typeof(ResultRes<MeRes>), StatusCodes.Status200OK)]
        public async Task<IActionResult> UpdateMe(ProfileUpdateReq request)
        {
            var response = new ResultRes<MeRes>();

            try
            {
                var userId = this.User.Claims.GetUserId();

                var (errorCode, me) = await profileService.UpdateDisplayName(userId, request.DisplayName);
                if (!string.IsNullOrEmpty(errorCode))
                {
                    return BusinessFailure(response, errorCode);
                }

                response.Success = true;
                response.Result = Mapper.Map<MeRes>(me);
                return Ok(response);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Update own profile failed");
                return InternalServerError(response, ProfileControllerMS.Update.Exception);
            }
        }

        [HttpPut]
        [Route("password")]
        [Authorize]
        [ProducesResponseType(typeof(ExecutionRes), StatusCodes.Status200OK)]
        public async Task<IActionResult> ChangePassword(ChangePasswordReq request)
        {
            var response = new ExecutionRes();

            try
            {
                var userId = this.User.Claims.GetUserId();

                var errorCode = await profileService.ChangePassword(userId, request.CurrentPassword, request.NewPassword);
                if (!string.IsNullOrEmpty(errorCode))
                {
                    return BusinessFailure(response, errorCode);
                }

                response.Success = true;
                return Ok(response);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Change own password failed");
                return InternalServerError(response, ProfileControllerMS.ChangePassword.Exception);
            }
        }

        [HttpPut]
        [Route("avatar")]
        [Authorize]
        [RequestSizeLimit(GlobalConstants.Avatar.MaxSizeBytes + 100_000)]
        [RequestFormLimits(MultipartBodyLengthLimit = GlobalConstants.Avatar.MaxSizeBytes)]
        [ProducesResponseType(typeof(ResultRes<AvatarRes>), StatusCodes.Status200OK)]
        public async Task<IActionResult> PutAvatar(IFormFile file, CancellationToken cancellationToken)
        {
            var response = new ResultRes<AvatarRes>();

            try
            {
                var userId = this.User.Claims.GetUserId();

                await using var stream = file.OpenReadStream();
                var (errorCode, avatarUrl) = await profileService.PutAvatar(userId, stream, file.Length, cancellationToken);
                if (!string.IsNullOrEmpty(errorCode))
                {
                    return BusinessFailure(response, errorCode);
                }

                response.Success = true;
                response.Result = new AvatarRes { AvatarUrl = avatarUrl! };
                return Ok(response);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Upload own avatar failed");
                return InternalServerError(response, ProfileControllerMS.Avatar.Exception);
            }
        }

        [HttpDelete]
        [Route("avatar")]
        [Authorize]
        [ProducesResponseType(typeof(ExecutionRes), StatusCodes.Status200OK)]
        public async Task<IActionResult> DeleteAvatar()
        {
            var response = new ExecutionRes();

            try
            {
                var userId = this.User.Claims.GetUserId();

                var errorCode = await profileService.DeleteAvatar(userId);
                if (!string.IsNullOrEmpty(errorCode))
                {
                    return BusinessFailure(response, errorCode);
                }

                response.Success = true;
                return Ok(response);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Delete own avatar failed");
                return InternalServerError(response, ProfileControllerMS.Avatar.Exception);
            }
        }
    }
}
