using GetWorkDone.Domain.SharedKernel;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace GetWorkDone.Api.Infrastructure;

/// <summary>
/// Maps <see cref="Result"/> failures to RFC 7807 ProblemDetails.
/// Never leaks exception messages, stack traces or internal identifiers.
/// </summary>
public static class ResultExtensions
{
    public static IResult ToProblem(this Result result)
    {
        if (result.IsSuccess)
        {
            throw new InvalidOperationException("Cannot convert a successful result to a problem response.");
        }

        var status = result.Error.Type switch
        {
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorType.Forbidden => StatusCodes.Status403Forbidden,
            _ => StatusCodes.Status500InternalServerError,
        };

        // A generic failure is an internal fault: do not echo the message.
        var detail = result.Error.Type == ErrorType.Failure
            ? "An unexpected error occurred."
            : result.Error.Message;

        var problem = new ProblemDetails
        {
            Status = status,
            Title = TitleFor(status),
            Detail = detail,
            Type = $"https://httpstatuses.io/{status}",
        };

        problem.Extensions["code"] = result.Error.Code;

        return Results.Problem(problem);
    }

    public static IResult ToProblem<T>(this Result<T> result) => ((Result)result).ToProblem();

    private static string TitleFor(int status) => status switch
    {
        StatusCodes.Status400BadRequest => "Invalid request",
        StatusCodes.Status401Unauthorized => "Authentication required",
        StatusCodes.Status403Forbidden => "Not permitted",
        StatusCodes.Status404NotFound => "Not found",
        StatusCodes.Status409Conflict => "Conflict",
        _ => "Server error",
    };
}
