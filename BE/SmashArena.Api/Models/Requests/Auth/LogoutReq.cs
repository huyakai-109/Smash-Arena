using System.ComponentModel.DataAnnotations;

namespace SmashArena.Api.Models.Requests.Auth
{
    public class LogoutReq
    {
        [Required]
        public Guid DeviceGuid { get; set; }
    }
}
