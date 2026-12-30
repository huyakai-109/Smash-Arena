using System.ComponentModel.DataAnnotations;
using SmashArena.Common.Enums;

namespace SmashArena.Api.Models.Requests.Users
{
    public class UserChangeRoleReq
    {
        [Required]
        [EnumDataType(typeof(AccountRole))]
        public AccountRole Role { get; set; }
    }
}
