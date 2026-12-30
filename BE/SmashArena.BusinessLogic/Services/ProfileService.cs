using SmashArena.BusinessLogic.Dtos.Profile;
using SmashArena.BusinessLogic.Storage;
using SmashArena.Common.Constants;
using SmashArena.Common.Constants.Messages;
using SmashArena.Common.Helpers;
using SmashArena.DataAccess.Entities;
using SmashArena.Repositories.UoW;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace SmashArena.BusinessLogic.Services
{
    public interface IProfileService
    {
        Task<(string ErrorCode, MeResDto? Me)> GetMe(long userId);

        Task<(string ErrorCode, MeResDto? Me)> UpdateDisplayName(long userId, string? displayName);

        Task<string> ChangePassword(long userId, string currentPassword, string newPassword);

        Task<(string ErrorCode, string? AvatarUrl)> PutAvatar(long userId, Stream content, long size, CancellationToken cancellationToken);

        Task<string> DeleteAvatar(long userId);
    }

    // Route api/v1/me: every action acts on the caller's own row only. The user id
    // always comes from the token (read in the controller), never from the route.
    public class ProfileService(
        IUnitOfWork unitOfWork,
        UserManager<User> userManager,
        IStorageService storageService) : IProfileService
    {
        public async Task<(string ErrorCode, MeResDto? Me)> GetMe(long userId)
        {
            var user = await unitOfWork.GetRepository<User>().FindById(userId);
            if (user == null)
            {
                return (ProfileControllerMS.Get.NotFound, null);
            }

            var role = await CurrentRoleName(userId);

            return (string.Empty, new MeResDto
            {
                Id = user.Id,
                UserName = user.UserName ?? string.Empty,
                Email = user.Email,
                DisplayName = user.DisplayName,
                Role = role ?? string.Empty,
                AvatarUrl = AvatarKeyHelper.BuildUrl(user.Id, user.AvatarObjectKey),
            });
        }

        // Null or blank clears the display name: the UI falls back to UserName.
        public async Task<(string ErrorCode, MeResDto? Me)> UpdateDisplayName(long userId, string? displayName)
        {
            var user = await unitOfWork.GetRepository<User>().FindById(userId);
            if (user == null)
            {
                return (ProfileControllerMS.Update.Exception, null);
            }

            // UnitOfWork.SaveChanges() trims strings and stores a blank one as null.
            user.DisplayName = displayName!;

            try
            {
                await unitOfWork.SaveChanges();
            }
            catch (DbUpdateConcurrencyException)
            {
                return (ProfileControllerMS.Update.Conflict, null);
            }

            return await GetMe(userId);
        }

        public async Task<string> ChangePassword(long userId, string currentPassword, string newPassword)
        {
            var user = await unitOfWork.GetRepository<User>().FindById(userId);
            if (user == null)
            {
                return ProfileControllerMS.ChangePassword.Exception;
            }

            var passwordCorrect = await userManager.CheckPasswordAsync(user, currentPassword);
            if (!passwordCorrect)
            {
                return ProfileControllerMS.ChangePassword.WrongPassword;
            }

            var result = await userManager.ChangePasswordAsync(user, currentPassword, newPassword);
            if (!result.Succeeded)
            {
                return ProfileControllerMS.ChangePassword.PolicyViolation;
            }

            // Revokes every session's refresh token, like an admin reset.
            var tokenRepo = await unitOfWork.GetRepository<UserToken>().QueryCondition(t => t.UserId == userId, disableTracking: false);
            var tokens = await tokenRepo.ToListAsync();
            if (tokens.Count > 0)
            {
                await unitOfWork.GetRepository<UserToken>().Delete(tokens);
                await unitOfWork.SaveChanges();
            }

            return string.Empty;
        }

        public async Task<(string ErrorCode, string? AvatarUrl)> PutAvatar(long userId, Stream content, long size, CancellationToken cancellationToken)
        {
            if (size <= 0)
            {
                return (ProfileControllerMS.Avatar.Empty, null);
            }

            if (size > GlobalConstants.Avatar.MaxSizeBytes)
            {
                return (ProfileControllerMS.Avatar.TooLarge, null);
            }

            // ReadAsync may return fewer bytes than asked: fill the header in a loop.
            var headerLength = (int)Math.Min(12, size);
            var header = new byte[headerLength];
            var totalRead = 0;
            while (totalRead < headerLength)
            {
                var read = await content.ReadAsync(header.AsMemory(totalRead, headerLength - totalRead), cancellationToken);
                if (read == 0)
                {
                    break;
                }

                totalRead += read;
            }

            if (!ImageContentSniffer.TryDetect(header[..totalRead], out var extension, out var contentType))
            {
                return (ProfileControllerMS.Avatar.UnsupportedType, null);
            }

            content.Position = 0;

            var user = await unitOfWork.GetRepository<User>().FindById(userId);
            if (user == null)
            {
                return (ProfileControllerMS.Avatar.Exception, null);
            }

            var key = AvatarKeyHelper.BuildKey(userId, Guid.NewGuid(), extension);

            var (putSucceeded, _) = await storageService.PutObject(key, content, size, contentType, cancellationToken);
            if (!putSucceeded)
            {
                return (ProfileControllerMS.Avatar.StorageUnavailable, null);
            }

            var oldKey = user.AvatarObjectKey;
            user.AvatarObjectKey = key;

            try
            {
                await unitOfWork.SaveChanges();
            }
            catch (DbUpdateConcurrencyException)
            {
                await storageService.RemovePrivate(key);
                return (ProfileControllerMS.Avatar.Conflict, null);
            }

            if (!string.IsNullOrEmpty(oldKey))
            {
                await storageService.RemovePrivate(oldKey);
            }

            return (string.Empty, AvatarKeyHelper.BuildUrl(userId, key));
        }

        public async Task<string> DeleteAvatar(long userId)
        {
            var user = await unitOfWork.GetRepository<User>().FindById(userId);
            if (user == null)
            {
                return ProfileControllerMS.Avatar.Exception;
            }

            if (string.IsNullOrEmpty(user.AvatarObjectKey))
            {
                return string.Empty;
            }

            var oldKey = user.AvatarObjectKey;
            user.AvatarObjectKey = null!;
            await unitOfWork.SaveChanges();

            await storageService.RemovePrivate(oldKey);

            return string.Empty;
        }

        private async Task<string?> CurrentRoleName(long userId)
        {
            var userRoleRepo = await unitOfWork.GetRepository<UserRole>().QueryAll();
            var roleRepo = await unitOfWork.GetRepository<Role>().QueryAll();

            var query =
                from ur in userRoleRepo
                join r in roleRepo on ur.RoleId equals r.Id
                where ur.UserId == userId
                orderby r.Id
                select r.Name;

            return await query.FirstOrDefaultAsync();
        }
    }
}
