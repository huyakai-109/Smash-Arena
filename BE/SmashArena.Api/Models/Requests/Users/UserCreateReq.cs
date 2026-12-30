using System.ComponentModel.DataAnnotations;
using SmashArena.Common.Constants;
using SmashArena.Common.Enums;

namespace SmashArena.Api.Models.Requests.Users
{
    public class UserCreateReq
    {
        [Required]
        [RegularExpression(@"^[A-Za-z0-9._-]{3,50}$")]
        public string UserName { get; set; } = string.Empty;

        [EmailAddress]
        [MaxLength(FieldLimits.User.EmailMaxLength)]
        public string? Email { get; set; }

        [MaxLength(FieldLimits.User.DisplayNameMaxLength)]
        public string? DisplayName { get; set; }

        [Required]
        [EnumDataType(typeof(AccountRole))]
        public AccountRole Role { get; set; }
    }
}
