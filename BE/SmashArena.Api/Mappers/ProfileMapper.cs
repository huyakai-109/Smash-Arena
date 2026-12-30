using AutoMapper;
using SmashArena.Api.Models.Responses.Profile;
using SmashArena.BusinessLogic.Dtos.Profile;

namespace SmashArena.Api.Mappers
{
    public class ProfileMapper : Profile
    {
        public ProfileMapper()
        {
            CreateMap<MeResDto, MeRes>();
        }
    }
}
