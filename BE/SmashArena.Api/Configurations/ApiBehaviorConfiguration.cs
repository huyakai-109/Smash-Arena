using SmashArena.Api.Models.Responses.Base;
using SmashArena.Common.Constants.Messages;
using Microsoft.AspNetCore.Mvc;

namespace SmashArena.Api.Configurations
{
    // Model-binding and validation failures return the project envelope
    // (ExecutionRes + Validates), not ASP.NET's default ProblemDetails.
    public static class ApiBehaviorConfiguration
    {
        public static void AddInvalidModelStateHandling(this IMvcBuilder builder)
        {
            builder.ConfigureApiBehaviorOptions(options =>
            {
                options.InvalidModelStateResponseFactory = context =>
                {
                    var validates = context.ModelState
                        .Where(entry => entry.Value?.Errors.Count > 0)
                        .Select(entry => new ValidateRes
                        {
                            Key = entry.Key,
                            Errors = entry.Value!.Errors
                                .Select(error => string.IsNullOrEmpty(error.ErrorMessage) ? "Invalid value" : error.ErrorMessage)
                                .ToArray(),
                        })
                        .ToArray();

                    var response = new ExecutionRes
                    {
                        Success = false,
                        ErrorCode = CommonMS.ValidationFailed,
                        Error = "Request validation failed",
                        Validates = validates,
                    };

                    return new BadRequestObjectResult(response);
                };
            });
        }
    }
}
