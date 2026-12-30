using AutoMapper;
using SmashArena.Api.Models.Requests.Examples;
using SmashArena.Api.Models.Responses.Examples;
using SmashArena.BusinessLogic.Dtos.Examples;

namespace SmashArena.Api.Mappers
{
    // Request/response <-> DTO only. Entities never reach this layer: services
    // project entities to DTOs themselves.
    public class ExampleMapper : Profile
    {
        public ExampleMapper()
        {
            CreateMap<ExampleSaveReq, ExampleSaveReqDto>();
            CreateMap<ExampleSearchReq, ExampleSearchDto>();
            CreateMap<ExampleDto, ExampleRes>();
        }
    }
}
