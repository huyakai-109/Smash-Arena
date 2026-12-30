using System.ComponentModel.DataAnnotations;
using SmashArena.Common.Constants;

namespace SmashArena.Api.Models.Requests.Profile
{
    public class ChangePasswordReq
    {
        [Required]
        [MaxLength(FieldLimits.User.PasswordMaxLength)]
        public string CurrentPassword { get; set; } = string.Empty;

        [Required]
        [MaxLength(FieldLimits.User.PasswordMaxLength)]
        public string NewPassword { get; set; } = string.Empty;
    }
}
