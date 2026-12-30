using System.ComponentModel.DataAnnotations;

namespace SmashArena.Api.Models.Requests.Auth
{
    // The refresh token itself travels in the HttpOnly cookie, never in the body.
    public class RefreshTokenReq
    {
        [Required]
        public Guid DeviceGuid { get; set; }

        // The expired access token.
        [Required]
        public string Token { get; set; } = string.Empty;
    }
}
