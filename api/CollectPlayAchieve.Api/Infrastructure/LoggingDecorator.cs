namespace CollectPlayAchieve.Api.Infrastructure;

internal static partial class LoggingDecorator
{
    internal sealed class CommandBaseHandler<TCommand>(
        ICommandHandler<TCommand> innerHandler,
        ILogger<CommandBaseHandler<TCommand>> logger
    ) : ICommandHandler<TCommand>
        where TCommand : ICommand
    {
        public async Task<Result> Handle(TCommand command, CancellationToken cancellationToken)
        {
            LogProcessing(logger, "command", typeof(TCommand).Name);
            var result = await HandleWithExceptionLogging(
                () => innerHandler.Handle(command, cancellationToken),
                logger,
                "command",
                typeof(TCommand).Name
            );
            LogResult(logger, "command", typeof(TCommand).Name, result);
            return result;
        }
    }

    internal sealed class CommandHandler<TCommand, TResponse>(
        ICommandHandler<TCommand, TResponse> innerHandler,
        ILogger<CommandHandler<TCommand, TResponse>> logger
    ) : ICommandHandler<TCommand, TResponse>
        where TCommand : ICommand<TResponse>
    {
        public async Task<Result<TResponse>> Handle(
            TCommand command,
            CancellationToken cancellationToken
        )
        {
            LogProcessing(logger, "command", typeof(TCommand).Name);
            var result = await HandleWithExceptionLogging(
                () => innerHandler.Handle(command, cancellationToken),
                logger,
                "command",
                typeof(TCommand).Name
            );
            LogResult(logger, "command", typeof(TCommand).Name, result);
            return result;
        }
    }

    internal sealed class QueryHandler<TQuery, TResponse>(
        IQueryHandler<TQuery, TResponse> innerHandler,
        ILogger<QueryHandler<TQuery, TResponse>> logger
    ) : IQueryHandler<TQuery, TResponse>
        where TQuery : IQuery<TResponse>
    {
        public async Task<Result<TResponse>> Handle(
            TQuery query,
            CancellationToken cancellationToken
        )
        {
            LogProcessing(logger, "query", typeof(TQuery).Name);
            var result = await HandleWithExceptionLogging(
                () => innerHandler.Handle(query, cancellationToken),
                logger,
                "query",
                typeof(TQuery).Name
            );
            LogResult(logger, "query", typeof(TQuery).Name, result);
            return result;
        }
    }

    private static async Task<TResult> HandleWithExceptionLogging<TResult>(
        Func<Task<TResult>> handle,
        ILogger logger,
        string kind,
        string name
    )
        where TResult : Result
    {
        try
        {
            return await handle();
        }
        catch (Exception exception)
        {
            LogException(logger, kind, name, exception);
            throw;
        }
    }

    private static void LogResult(ILogger logger, string kind, string name, Result result)
    {
        if (result.IsSuccess)
        {
            LogCompleted(logger, kind, name);
        }
        else
        {
            LogFailed(logger, kind, name, result.Error);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Processing {Kind} {Request}")]
    private static partial void LogProcessing(ILogger logger, string kind, string request);

    [LoggerMessage(Level = LogLevel.Information, Message = "Completed {Kind} {Request}")]
    private static partial void LogCompleted(ILogger logger, string kind, string request);

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "Completed {Kind} {Request} with error {Error}"
    )]
    private static partial void LogFailed(ILogger logger, string kind, string request, Error error);

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "Unhandled exception processing {Kind} {Request}"
    )]
    private static partial void LogException(
        ILogger logger,
        string kind,
        string request,
        Exception exception
    );
}
