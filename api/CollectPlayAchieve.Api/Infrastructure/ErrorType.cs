namespace CollectPlayAchieve.Api.Infrastructure;

internal enum ErrorType
{
    None,
    Validation,
    Conflict,
    Unauthorized,
    Forbidden,
    InternalServerError,
}
