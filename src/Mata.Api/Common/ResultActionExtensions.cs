using Mata.Contracts.Common;
using Mata.Shared;
using Microsoft.AspNetCore.Mvc;

namespace Mata.Api.Common;

public static class ResultActionExtensions
{
    public static ActionResult<T> ToActionResult<T>(this Result<T> result, ControllerBase controller)
    {
        if (result.IsSuccess)
            return controller.Ok(result.Value);

        return MapError(result.Error!, controller);
    }

    public static IActionResult ToActionResult(this Result result, ControllerBase controller)
    {
        if (result.IsSuccess)
            return controller.NoContent();

        return MapError(result.Error!, controller);
    }

    private static ObjectResult MapError(AppError error, ControllerBase controller)
    {
        var status = error.Type switch
        {
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorType.Forbidden => StatusCodes.Status403Forbidden,
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            ErrorType.RateLimited => StatusCodes.Status429TooManyRequests,
            _ => StatusCodes.Status500InternalServerError
        };

        var payload = new ApiErrorResponse
        {
            Code = error.Code,
            Message = error.Message,
            TraceId = controller.HttpContext.TraceIdentifier
        };

        return controller.StatusCode(status, payload);
    }
}
