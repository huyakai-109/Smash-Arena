using AutoMapper;
using SmashArena.Api.Models.Requests.Users;
using SmashArena.Api.Models.Responses.Users;
using SmashArena.BusinessLogic.Dtos.Users;

namespace SmashArena.Api.Mappers
{
    public class UserMapper : Profile
    {
        public UserMapper()
        {
            CreateMap<UserSearchReq, UserSearchDto>();
            CreateMap<UserCreateReq, UserCreateReqDto>()
                .ForMember(d => d.Role, o => o.MapFrom(s => s.Role.ToString()));
            CreateMap<UserAdminResDto, UserAdminRes>();
            CreateMap<UserCreatedResDto, UserCreatedRes>();
        }
    }
}
