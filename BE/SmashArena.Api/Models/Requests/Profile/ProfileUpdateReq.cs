using System.ComponentModel.DataAnnotations;
using SmashArena.Common.Constants;

namespace SmashArena.Api.Models.Requests.Profile
{
    public class ProfileUpdateReq
    {
        [MaxLength(FieldLimits.User.DisplayNameMaxLength)]
        public string? DisplayName { get; set; }
    }
}
