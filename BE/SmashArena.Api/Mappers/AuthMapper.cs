using AutoMapper;
using SmashArena.Api.Models.Responses.Auth;
using SmashArena.BusinessLogic.Dtos.Auth;

namespace SmashArena.Api.Mappers
{
    public class AuthMapper : Profile
    {
        public AuthMapper()
        {
            CreateMap<LoginResultDto, LoginRes>();
            CreateMap<RefreshTokenDto, RefreshTokenRes>();
        }
    }
}
