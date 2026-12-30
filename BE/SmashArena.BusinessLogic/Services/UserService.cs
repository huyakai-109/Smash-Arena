using SmashArena.BusinessLogic.Dtos.Base;
using SmashArena.BusinessLogic.Dtos.Users;
using SmashArena.BusinessLogic.Ports;
using SmashArena.BusinessLogic.Storage;
using SmashArena.Common.Constants;
using SmashArena.Common.Constants.Messages;
using SmashArena.Common.Enums;
using SmashArena.Common.Helpers;
using SmashArena.DataAccess.Entities;
using SmashArena.Repositories.UoW;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace SmashArena.BusinessLogic.Services
{
    // Account administration (policy ManageUsers; listing with ViewUsers).
    // Every user carries exactly one role; deactivated accounts cannot log in or
    // refresh, and the last active Admin can be neither demoted nor deactivated.
    public interface IUserService
    {
        Task<Pagination<UserAdminResDto>> Search(UserSearchDto search, CancellationToken cancellationToken);

        Task<(string ErrorCode, UserAdminResDto? User)> GetDetail(long id);

        Task<(string ErrorCode, UserCreatedResDto? Result)> Create(UserCreateReqDto requestDto);

        Task<(string ErrorCode, UserAdminResDto? User)> ChangeRole(long id, AccountRole role);

        Task<(string ErrorCode, UserAdminResDto? User)> Deactivate(long id, long actorUserId);

        Task<(string ErrorCode, UserAdminResDto? User)> Activate(long id);

        Task<(string ErrorCode, string? TemporaryPassword)> ResetPassword(long id);

        Task<(string ErrorCode, UserAdminResDto? User)> Unlock(long id);

        Task<string> RemoveAvatar(long id);

        Task<(string ErrorCode, string? AvatarObjectKey)> GetAvatarObjectKey(long id);
    }

    public class UserService(
        IUnitOfWork unitOfWork,
        UserManager<User> userManager,
        IStorageService storageService,
        IRealtimeNotifier realtimeNotifier) : IUserService
    {
        private static readonly string[] SortableColumns =
            [nameof(UserAdminResDto.UserName), nameof(UserAdminResDto.DisplayName), nameof(UserAdminResDto.Email), nameof(UserAdminResDto.CreatedAt)];

        // Soft-deleted users are excluded by User's query filter. The role is the
        // lowest RoleId of the user, so the result is deterministic.
        public async Task<Pagination<UserAdminResDto>> Search(UserSearchDto search, CancellationToken cancellationToken)
        {
            var users = await unitOfWork.GetRepository<User>().QueryAll();

            if (!string.IsNullOrWhiteSpace(search.Keyword))
            {
                var keyword = search.Keyword.Trim();
                users = users.Where(u => u.UserName!.Contains(keyword)
                    || (u.DisplayName != null && u.DisplayName.Contains(keyword))
                    || (u.Email != null && u.Email.Contains(keyword)));
            }

            if (search.IsActive.HasValue)
            {
                users = search.IsActive.Value ? users.Where(u => u.DeactivatedAt == null) : users.Where(u => u.DeactivatedAt != null);
            }

            var sortColumn = SortableColumns.FirstOrDefault(c => string.Equals(c, search.SortColumn, StringComparison.OrdinalIgnoreCase))
                ?? nameof(UserAdminResDto.UserName);
            users = sortColumn switch
            {
                nameof(UserAdminResDto.DisplayName) => search.Ascending ? users.OrderBy(u => u.DisplayName) : users.OrderByDescending(u => u.DisplayName),
                nameof(UserAdminResDto.Email) => search.Ascending ? users.OrderBy(u => u.Email) : users.OrderByDescending(u => u.Email),
                nameof(UserAdminResDto.CreatedAt) => search.Ascending ? users.OrderBy(u => u.CreatedAt) : users.OrderByDescending(u => u.CreatedAt),
                _ => search.Ascending ? users.OrderBy(u => u.UserName) : users.OrderByDescending(u => u.UserName),
            };

            var page = await Pagination<User>.CreateAsync(users, search.PageNumber, search.PageSize, cancellationToken);

            var ids = page.Items.Select(u => u.Id).ToList();
            var roleNames = await RoleNamesOf(ids);
            var now = DateTimeHelper.GetDtOffset();

            return page.Map(u => ToAdminDto(u, roleNames.GetValueOrDefault(u.Id), IsLockedOutAt(u, now)));
        }

        public async Task<(string ErrorCode, UserAdminResDto? User)> GetDetail(long id)
        {
            var user = await unitOfWork.GetRepository<User>().FindById(id);
            if (user == null)
            {
                return (UserControllerMS.Get.NotFound, null);
            }

            return (string.Empty, await BuildAdminDto(user));
        }

        // Validate before mutating. The temporary password is server-generated,
        // returned once and never logged; MustChangePassword forces the holder
        // through POST auth/password/change-required before normal login works.
        public async Task<(string ErrorCode, UserCreatedResDto? Result)> Create(UserCreateReqDto requestDto)
        {
            if (await userManager.FindByNameAsync(requestDto.UserName) != null)
            {
                return (UserControllerMS.Create.UserNameTaken, null);
            }

            if (!string.IsNullOrWhiteSpace(requestDto.Email) && await userManager.FindByEmailAsync(requestDto.Email) != null)
            {
                return (UserControllerMS.Create.EmailTaken, null);
            }

            var roles = await unitOfWork.GetRepository<Role>().QueryAll();
            var role = await roles.SingleOrDefaultAsync(r => r.Name == requestDto.Role);
            if (role == null)
            {
                return (UserControllerMS.Create.Exception, null);
            }

            var temporaryPassword = CommonHelper.GeneratePassword();
            var user = new User
            {
                UserName = requestDto.UserName,
                Email = requestDto.Email,
                DisplayName = requestDto.DisplayName,
                EmailConfirmed = false,
                LockoutEnabled = true,
                MustChangePassword = true,
            };

            var createResult = await userManager.CreateAsync(user, temporaryPassword);
            if (!createResult.Succeeded)
            {
                return (UserControllerMS.Create.Exception, null);
            }

            await unitOfWork.GetRepository<UserRole>().Add(new UserRole { UserId = user.Id, RoleId = role.Id });
            await unitOfWork.SaveChanges();

            var dto = await BuildAdminDto(user, roleName: role.Name);
            return (string.Empty, new UserCreatedResDto { User = dto, TemporaryPassword = temporaryPassword });
        }

        public async Task<(string ErrorCode, UserAdminResDto? User)> ChangeRole(long id, AccountRole role)
        {
            var user = await unitOfWork.GetRepository<User>().FindById(id);
            if (user == null)
            {
                return (UserControllerMS.ChangeRole.NotFound, null);
            }

            var userRoles = await unitOfWork.GetRepository<UserRole>().QueryCondition(ur => ur.UserId == id);
            var userRole = await userRoles.FirstOrDefaultAsync();
            if (userRole == null)
            {
                return (UserControllerMS.ChangeRole.NotFound, null);
            }

            var newRoleName = RoleName(role);
            var currentRoleName = await CurrentRoleName(id);
            if (currentRoleName == newRoleName)
            {
                return (string.Empty, await BuildAdminDto(user, roleName: currentRoleName));
            }

            if (currentRoleName == RolePolicies.Admin.Name && await IsLastActiveAdmin(id))
            {
                return (UserControllerMS.ChangeRole.LastAdmin, null);
            }

            var roles = await unitOfWork.GetRepository<Role>().QueryAll();
            var targetRole = await roles.SingleAsync(r => r.Name == newRoleName);

            // RoleId is part of UserRole's composite key: EF cannot modify it in place,
            // so the row is replaced. Bumping the stamp makes a concurrent change fail.
            user.ConcurrencyStamp = Guid.NewGuid().ToString();
            await unitOfWork.GetRepository<UserRole>().Delete(new List<UserRole> { userRole });
            await unitOfWork.GetRepository<UserRole>().Add(new UserRole { UserId = id, RoleId = targetRole.Id });

            try
            {
                await unitOfWork.SaveChanges();
            }
            catch (DbUpdateConcurrencyException)
            {
                return (UserControllerMS.ChangeRole.Conflict, null);
            }

            return (string.Empty, await BuildAdminDto(user, roleName: newRoleName));
        }

        // Idempotent. Revokes refresh tokens, rotates SecurityStamp and tells open
        // clients to sign out; an access token already issued lives until it expires.
        public async Task<(string ErrorCode, UserAdminResDto? User)> Deactivate(long id, long actorUserId)
        {
            var user = await unitOfWork.GetRepository<User>().FindById(id);
            if (user == null)
            {
                return (UserControllerMS.Deactivate.NotFound, null);
            }

            if (actorUserId == id)
            {
                return (UserControllerMS.Deactivate.Self, null);
            }

            if (user.DeactivatedAt.HasValue)
            {
                return (string.Empty, await BuildAdminDto(user));
            }

            if (await CurrentRoleName(id) == RolePolicies.Admin.Name && await IsLastActiveAdmin(id))
            {
                return (UserControllerMS.Deactivate.LastAdmin, null);
            }

            user.DeactivatedAt = DateTimeHelper.GetDtOffset();

            try
            {
                await userManager.UpdateSecurityStampAsync(user);
                await RevokeRefreshTokens(id);
                await unitOfWork.SaveChanges();
            }
            catch (DbUpdateConcurrencyException)
            {
                return (UserControllerMS.Deactivate.Conflict, null);
            }

            await realtimeNotifier.SendToUser(id, RealtimeMethods.ForceLogout, new { reason = "deactivated" });

            return (string.Empty, await BuildAdminDto(user));
        }

        public async Task<(string ErrorCode, UserAdminResDto? User)> Activate(long id)
        {
            var user = await unitOfWork.GetRepository<User>().FindById(id);
            if (user == null)
            {
                return (UserControllerMS.Activate.NotFound, null);
            }

            if (!user.DeactivatedAt.HasValue)
            {
                return (string.Empty, await BuildAdminDto(user));
            }

            user.DeactivatedAt = null;

            try
            {
                await unitOfWork.SaveChanges();
            }
            catch (DbUpdateConcurrencyException)
            {
                return (UserControllerMS.Activate.Conflict, null);
            }

            return (string.Empty, await BuildAdminDto(user));
        }

        public async Task<(string ErrorCode, string? TemporaryPassword)> ResetPassword(long id)
        {
            var user = await unitOfWork.GetRepository<User>().FindById(id);
            if (user == null)
            {
                return (UserControllerMS.ResetPassword.NotFound, null);
            }

            var temporaryPassword = CommonHelper.GeneratePassword();

            var removeResult = await userManager.RemovePasswordAsync(user);
            if (!removeResult.Succeeded)
            {
                return (UserControllerMS.ResetPassword.Conflict, null);
            }

            var addResult = await userManager.AddPasswordAsync(user, temporaryPassword);
            if (!addResult.Succeeded)
            {
                return (UserControllerMS.ResetPassword.Conflict, null);
            }

            user.MustChangePassword = true;
            await userManager.SetLockoutEndDateAsync(user, null);
            await userManager.ResetAccessFailedCountAsync(user);
            await RevokeRefreshTokens(id);
            await unitOfWork.SaveChanges();

            await realtimeNotifier.SendToUser(id, RealtimeMethods.ForceLogout, new { reason = "passwordReset" });

            return (string.Empty, temporaryPassword);
        }

        // Clears the lockout only: never the password, refresh tokens or SecurityStamp.
        public async Task<(string ErrorCode, UserAdminResDto? User)> Unlock(long id)
        {
            var user = await unitOfWork.GetRepository<User>().FindById(id);
            if (user == null)
            {
                return (UserControllerMS.Unlock.NotFound, null);
            }

            if (!user.LockoutEnd.HasValue && user.AccessFailedCount == 0)
            {
                return (string.Empty, await BuildAdminDto(user));
            }

            user.LockoutEnd = null;
            user.AccessFailedCount = 0;

            try
            {
                await unitOfWork.SaveChanges();
            }
            catch (DbUpdateConcurrencyException)
            {
                return (UserControllerMS.Unlock.Conflict, null);
            }

            return (string.Empty, await BuildAdminDto(user));
        }

        public async Task<string> RemoveAvatar(long id)
        {
            var user = await unitOfWork.GetRepository<User>().FindById(id);
            if (user == null)
            {
                return UserControllerMS.RemoveAvatar.NotFound;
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

        public async Task<(string ErrorCode, string? AvatarObjectKey)> GetAvatarObjectKey(long id)
        {
            var user = await unitOfWork.GetRepository<User>().FindById(id);
            if (user == null || string.IsNullOrEmpty(user.AvatarObjectKey))
            {
                return (UserControllerMS.Avatar.NotFound, null);
            }

            return (string.Empty, user.AvatarObjectKey);
        }

        private async Task RevokeRefreshTokens(long userId)
        {
            var tokens = await unitOfWork.GetRepository<UserToken>().QueryCondition(t => t.UserId == userId, disableTracking: false);
            var list = await tokens.ToListAsync();
            if (list.Count > 0)
            {
                await unitOfWork.GetRepository<UserToken>().Delete(list);
            }
        }

        private async Task<UserAdminResDto> BuildAdminDto(User user, string? roleName = null)
        {
            roleName ??= await CurrentRoleName(user.Id);
            var isLockedOut = await userManager.IsLockedOutAsync(user);
            return ToAdminDto(user, roleName, isLockedOut);
        }

        // Identity's own rule (UserManager.IsLockedOutAsync), for lists where calling it per user is too slow.
        private static bool IsLockedOutAt(User user, DateTimeOffset now) =>
            user.LockoutEnabled && user.LockoutEnd.HasValue && user.LockoutEnd.Value >= now;

        private static UserAdminResDto ToAdminDto(User user, string? roleName, bool isLockedOut) => new()
        {
            Id = user.Id,
            UserName = user.UserName ?? string.Empty,
            Email = user.Email,
            DisplayName = user.DisplayName,
            Role = roleName ?? string.Empty,
            IsActive = user.DeactivatedAt == null,
            DeactivatedAt = user.DeactivatedAt,
            MustChangePassword = user.MustChangePassword,
            IsLockedOut = isLockedOut,
            LockoutEnd = isLockedOut ? user.LockoutEnd : null,
            AccessFailedCount = user.AccessFailedCount,
            CreatedAt = user.CreatedAt,
            AvatarUrl = AvatarKeyHelper.BuildUrl(user.Id, user.AvatarObjectKey),
        };

        private async Task<Dictionary<long, string>> RoleNamesOf(List<long> userIds)
        {
            var userRoles = await unitOfWork.GetRepository<UserRole>().QueryAll();
            var roles = await unitOfWork.GetRepository<Role>().QueryAll();

            var rows = await (from ur in userRoles
                              join r in roles on ur.RoleId equals r.Id
                              where userIds.Contains(ur.UserId)
                              select new { ur.UserId, r.Id, r.Name }).ToListAsync();

            return rows.GroupBy(x => x.UserId).ToDictionary(g => g.Key, g => g.OrderBy(x => x.Id).First().Name ?? string.Empty);
        }

        private async Task<string?> CurrentRoleName(long userId)
        {
            var userRoles = await unitOfWork.GetRepository<UserRole>().QueryAll();
            var roles = await unitOfWork.GetRepository<Role>().QueryAll();

            return await (from ur in userRoles
                          join r in roles on ur.RoleId equals r.Id
                          where ur.UserId == userId
                          orderby r.Id
                          select r.Name).FirstOrDefaultAsync();
        }

        // Counts every other active Admin, excluding the target user.
        private async Task<bool> IsLastActiveAdmin(long excludingUserId)
        {
            var userRoles = await unitOfWork.GetRepository<UserRole>().QueryAll();
            var users = await unitOfWork.GetRepository<User>().QueryAll();

            return !await (from ur in userRoles
                           join u in users on ur.UserId equals u.Id
                           where ur.RoleId == RolePolicies.Admin.Id && u.Id != excludingUserId && u.DeactivatedAt == null
                           select u.Id).AnyAsync();
        }

        private static string RoleName(AccountRole role) => role switch
        {
            AccountRole.Admin => RolePolicies.Admin.Name,
            AccountRole.User => RolePolicies.User.Name,
            _ => throw new ArgumentOutOfRangeException(nameof(role)),
        };
    }
}
