using CTRMate.Application;

namespace CTRMate.Api.Endpoints;

internal static class ResultExtensions
{
    public static IResult ToHttp<T>(this Result<T> result, Func<T, IResult>? onSuccess = null)
    {
        if (result.IsSuccess)
        {
            return onSuccess is null ? Results.Ok(result.Value) : onSuccess(result.Value!);
        }

        var error = result.Error!;
        return error.Kind switch
        {
            ErrorKind.NotFound => Results.Problem(error.Message, statusCode: StatusCodes.Status404NotFound),
            ErrorKind.Conflict => Results.Problem(error.Message, statusCode: StatusCodes.Status409Conflict),
            _ when error.Fields is not null => Results.ValidationProblem(
                error.Fields.ToDictionary(f => f.Key, f => f.Value), detail: error.Message),
            _ => Results.Problem(error.Message, statusCode: StatusCodes.Status400BadRequest),
        };
    }
}
