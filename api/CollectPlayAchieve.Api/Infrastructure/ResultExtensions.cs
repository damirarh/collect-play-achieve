namespace CollectPlayAchieve.Api.Infrastructure;

internal static class ResultExtensions
{
    extension(Result result)
    {
        public IResult ToProblemDetails()
        {
            if (result.Error.Type == ErrorType.Validation)
            {
                return TypedResults.ValidationProblem(
                    result.Error.ValidationErrors ?? new Dictionary<string, string[]>(),
                    title: result.Error.Code,
                    detail: result.Error.Description
                );
            }

            return TypedResults.Problem(
                title: result.Error.Code,
                detail: result.Error.Description,
                statusCode: GetStatusCode(result.Error.Type)
            );
        }
    }

    private static int GetStatusCode(ErrorType errorType) =>
        errorType switch
        {
            ErrorType.None => StatusCodes.Status200OK,
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorType.Forbidden => StatusCodes.Status403Forbidden,
            _ => StatusCodes.Status500InternalServerError,
        };
}
