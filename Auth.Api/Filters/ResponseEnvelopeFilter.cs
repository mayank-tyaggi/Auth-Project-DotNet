using Auth.Common.Responses;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Auth.Api.Filters;

public class ResponseEnvelopeFilter : IAsyncResultFilter
{
    public async Task OnResultExecutionAsync(ResultExecutingContext context, ResultExecutionDelegate next)
    {
        if (context.Result is ObjectResult objectResult)
        {
            var statusCode = objectResult.StatusCode ?? StatusCodes.Status200OK;

            if (objectResult.Value is ApiResponse<object> || IsApiResponseGeneric(objectResult.Value))
            {
                await next();
                return;
            }

            if (statusCode is >= 200 and < 300)
            {
                var envelope = new ApiResponse<object?>
                {
                    Success = true,
                    StatusCode = statusCode,
                    Data = objectResult.Value
                };

                context.Result = new ObjectResult(envelope) { StatusCode = statusCode };
            }
        }
        else if (context.Result is EmptyResult or NoContentResult)
        {
            context.Result = new ObjectResult(new ApiResponse<object?>
            {
                Success = true,
                StatusCode = StatusCodes.Status204NoContent
            })
            { StatusCode = StatusCodes.Status204NoContent };
        }

        await next();
    }

    private static bool IsApiResponseGeneric(object? value)
    {
        if (value is null) return false;
        var type = value.GetType();
        return type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ApiResponse<>);
    }
}
