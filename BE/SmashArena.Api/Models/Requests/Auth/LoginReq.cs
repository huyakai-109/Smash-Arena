using System.ComponentModel.DataAnnotations;
using SmashArena.Common.Constants;

namespace SmashArena.Api.Models.Requests.Auth
{
    public class LoginReq
    {
        // One refresh token per browser/device; the client generates and keeps it.
        [Required]
        public Guid DeviceGuid { get; set; }

        [Required]
        [MaxLength(FieldLimits.User.UserNameMaxLength)]
        public string Username { get; set; } = string.Empty;

        [Required]
        [MaxLength(FieldLimits.User.PasswordMaxLength)]
        public string Password { get; set; } = string.Empty;
    }
}
