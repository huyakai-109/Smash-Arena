using SmashArena.Api.Models.Requests.Base;

namespace SmashArena.Api.Models.Requests.Users
{
    public class UserSearchReq : SearchReq
    {
        public bool? IsActive { get; set; }
    }
}
