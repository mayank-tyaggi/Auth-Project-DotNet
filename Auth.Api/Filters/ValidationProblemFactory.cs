using Auth.Common.Responses;
using Microsoft.AspNetCore.Mvc;

namespace Auth.Api.Filters;

public static class ValidationProblemFactory
{
    public static IActionResult Create(ActionContext context)
    {
        var errors = context.ModelState
            .Where(kvp => kvp.Value is not null && kvp.Value.Errors.Count > 0)
            .SelectMany(kvp => kvp.Value!.Errors.Select(e =>
                string.IsNullOrWhiteSpace(e.ErrorMessage)
                    ? $"{kvp.Key} is invalid."
                    : $"{kvp.Key}: {e.ErrorMessage}"))
            .ToList();

        var envelope = ApiResponse<object>.Fail(
            "One or more validation errors occurred.",
            StatusCodes.Status400BadRequest,
            errors);

        return new BadRequestObjectResult(envelope);
    }
}
