using AutoMapper;
using SmashArena.Api.Models.Responses.Base;
using SmashArena.BusinessLogic.Dtos.Base;
using SmashArena.Common.Constants.Messages;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SmashArena.Api.Controllers
{
    // Every controller: [Authorize] by default, the envelope (ExecutionRes /
    // ResultRes<T> / PaginationResultRes<T>), and each action body in
    // try/catch -> Logger.LogError(ex, ...) -> InternalServerError.
    // A business failure is 400 + an ErrorCode constant; the client branches on it.
    [Authorize]
    [ApiController]
    public class BaseController(
        ILogger<BaseController> logger,
        IMapper mapper) : ControllerBase
    {
        protected IMapper Mapper { get; } = mapper;

        protected ILogger<BaseController> Logger { get; } = logger;

        [NonAction]
        protected IActionResult BusinessFailure(ExecutionRes response, string errorCode)
        {
            response.Success = false;
            response.ErrorCode = errorCode;
            return BadRequest(response);
        }

        [NonAction]
        protected IActionResult InternalServerError(ExecutionRes response, string? errorCode = null)
        {
            response.Success = false;
            response.ErrorCode ??= errorCode ?? CommonMS.InternalError;
            response.Error = string.IsNullOrEmpty(response.Error) ? "Something went wrong. Please try again later" : response.Error;
            return StatusCode(StatusCodes.Status500InternalServerError, response);
        }

        [NonAction]
        protected static PaginationRes ToPaginationRes<T>(Pagination<T> page) => new()
        {
            PageNumber = page.PageNumber,
            PageSize = page.PageSize,
            TotalPages = page.TotalPages,
            TotalItems = page.TotalItems,
            CurrentCount = page.Items.Count,
        };
    }
}
