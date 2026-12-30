using AutoMapper;
using SmashArena.Api.Models.Requests.Base;
using SmashArena.BusinessLogic.Dtos.Base;

namespace SmashArena.Api.Mappers
{
    public class BaseMapper : Profile
    {
        public BaseMapper()
        {
            CreateMap<SearchReq, SearchDto>();
        }
    }
}
