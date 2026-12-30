using Asp.Versioning;
using AutoMapper;
using SmashArena.Api.Filters;
using SmashArena.Api.Models.Requests.Examples;
using SmashArena.Api.Models.Responses.Base;
using SmashArena.Api.Models.Responses.Examples;
using SmashArena.BusinessLogic.Dtos.Examples;
using SmashArena.BusinessLogic.Services;
using SmashArena.Common.Constants;
using SmashArena.Common.Constants.Messages;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SmashArena.Api.Controllers.V1
{
    // The reference controller: route api/v{version}/<feature>, one policy per
    // action, request -> DTO -> service -> DTO -> response, the envelope, and
    // one error-code constant per failure. Copy it for a new feature.
    [ApiVersion("1.0")]
    [Route("api/v{version:apiVersion}/examples")]
    public class ExampleController(
        ILogger<ExampleController> logger,
        IMapper mapper,
        IExampleService exampleService) : BaseController(logger, mapper)
    {
        [HttpGet]
        [Route("")]
        [Authorize(Policy = Permissions.Examples.ViewExamples)]
        [ProducesResponseType(typeof(PaginationResultRes<List<ExampleRes>>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetList([FromQuery] ExampleSearchReq request, CancellationToken cancellationToken)
        {
            var response = new PaginationResultRes<List<ExampleRes>>();

            try
            {
                var (errorCode, page) = await exampleService.Search(Mapper.Map<ExampleSearchDto>(request), cancellationToken);
                if (!string.IsNullOrEmpty(errorCode))
                {
                    return BusinessFailure(response, errorCode);
                }

                response.Success = true;
                response.Result = Mapper.Map<List<ExampleRes>>(page!.Items);
                response.Pagination = ToPaginationRes(page);
                return Ok(response);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Get example list failed");
                return InternalServerError(response, ExampleControllerMS.GetList.Exception);
            }
        }

        [HttpGet]
        [Route("{id:long}")]
        [Authorize(Policy = Permissions.Examples.ViewExamples)]
        [ProducesResponseType(typeof(ResultRes<ExampleRes>), StatusCodes.Status200OK)]
        public async Task<IActionResult> Get([FromRoute] long id, CancellationToken cancellationToken)
        {
            var response = new ResultRes<ExampleRes>();

            try
            {
                var (errorCode, example) = await exampleService.Get(id, cancellationToken);
                if (!string.IsNullOrEmpty(errorCode))
                {
                    return BusinessFailure(response, errorCode);
                }

                response.Success = true;
                response.Result = Mapper.Map<ExampleRes>(example);
                return Ok(response);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Get example {Id} failed", id);
                return InternalServerError(response, ExampleControllerMS.Get.Exception);
            }
        }

        [HttpPost]
        [Route("")]
        [Authorize(Policy = Permissions.Examples.ManageExamples)]
        [ProducesResponseType(typeof(ResultRes<ExampleRes>), StatusCodes.Status200OK)]
        public async Task<IActionResult> Create(ExampleSaveReq request)
        {
            var response = new ResultRes<ExampleRes>();

            try
            {
                var (errorCode, example) = await exampleService.Create(Mapper.Map<ExampleSaveReqDto>(request));
                if (!string.IsNullOrEmpty(errorCode))
                {
                    return BusinessFailure(response, errorCode);
                }

                response.Success = true;
                response.Result = Mapper.Map<ExampleRes>(example);
                return Ok(response);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Create example failed");
                return InternalServerError(response, ExampleControllerMS.Create.Exception);
            }
        }

        [HttpPut]
        [Route("{id:long}")]
        [Authorize(Policy = Permissions.Examples.ManageExamples)]
        [ProducesResponseType(typeof(ResultRes<ExampleRes>), StatusCodes.Status200OK)]
        public async Task<IActionResult> Update([FromRoute] long id, ExampleSaveReq request)
        {
            var response = new ResultRes<ExampleRes>();

            try
            {
                var (errorCode, example) = await exampleService.Update(id, Mapper.Map<ExampleSaveReqDto>(request));
                if (!string.IsNullOrEmpty(errorCode))
                {
                    return BusinessFailure(response, errorCode);
                }

                response.Success = true;
                response.Result = Mapper.Map<ExampleRes>(example);
                return Ok(response);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Update example {Id} failed", id);
                return InternalServerError(response, ExampleControllerMS.Update.Exception);
            }
        }

        [HttpDelete]
        [Route("{id:long}")]
        [Authorize(Policy = Permissions.Examples.ManageExamples)]
        [ProducesResponseType(typeof(ExecutionRes), StatusCodes.Status200OK)]
        public async Task<IActionResult> Delete([FromRoute] long id)
        {
            var response = new ExecutionRes();

            try
            {
                var errorCode = await exampleService.Delete(id);
                if (!string.IsNullOrEmpty(errorCode))
                {
                    return BusinessFailure(response, errorCode);
                }

                response.Success = true;
                return Ok(response);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Delete example {Id} failed", id);
                return InternalServerError(response, ExampleControllerMS.Delete.Exception);
            }
        }

        // File upload: bounded size and extension at the boundary, stored in the
        // public MinIO bucket under a server-generated name.
        [HttpPost]
        [Route("{id:long}/attachment")]
        [Authorize(Policy = Permissions.Examples.ManageExamples)]
        [RequestSizeLimit(MaxAttachmentBytes + 64 * 1024)]
        [RequestFormLimits(MultipartBodyLengthLimit = MaxAttachmentBytes)]
        [ProducesResponseType(typeof(ResultRes<ExampleRes>), StatusCodes.Status200OK)]
        public async Task<IActionResult> UploadAttachment(
            [FromRoute] long id,
            [MaxFileSize(MaxAttachmentMb)][AllowedExtensions(".pdf", ".png", ".jpg", ".jpeg", ".xlsx", ".docx")] IFormFile file)
        {
            var response = new ResultRes<ExampleRes>();

            try
            {
                var (errorCode, example) = await exampleService.UploadAttachment(id, file);
                if (!string.IsNullOrEmpty(errorCode))
                {
                    return BusinessFailure(response, errorCode);
                }

                response.Success = true;
                response.Result = Mapper.Map<ExampleRes>(example);
                return Ok(response);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Upload attachment of example {Id} failed", id);
                return InternalServerError(response, ExampleControllerMS.Upload.Exception);
            }
        }

        [HttpGet]
        [Route("export")]
        [Authorize(Policy = Permissions.Examples.ViewExamples)]
        [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
        public async Task<IActionResult> Export([FromQuery] ExampleSearchReq request, CancellationToken cancellationToken)
        {
            var response = new ExecutionRes();

            try
            {
                var content = await exampleService.ExportExcel(Mapper.Map<ExampleSearchDto>(request), cancellationToken);
                return File(content, GlobalConstants.Files.ExcelContentType, $"examples.{GlobalConstants.Files.ExcelExtension}");
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Export examples failed");
                return InternalServerError(response, ExampleControllerMS.Export.Exception);
            }
        }

        private const int MaxAttachmentMb = 10;
        private const int MaxAttachmentBytes = MaxAttachmentMb * 1024 * 1024;
    }
}
