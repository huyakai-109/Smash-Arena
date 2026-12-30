using SmashArena.Api.Models.Requests.Base;

namespace SmashArena.Api.Models.Requests.Examples
{
    public class ExampleSearchReq : SearchReq
    {
        public bool? IsActive { get; set; }
    }
}
