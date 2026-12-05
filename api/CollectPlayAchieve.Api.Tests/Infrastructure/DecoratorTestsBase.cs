using CollectPlayAchieve.Api.Infrastructure;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using TUnit.Mocks.Logging;

namespace CollectPlayAchieve.Api.Tests.Infrastructure;

internal abstract class DecoratorTestsBase
{
    protected static ServiceProvider CreateServices(
        TestHandlerBase handler,
        MockLogger? logs,
        params IValidator<TestRequest>[] validators
    )
    {
        var services = new ServiceCollection();

        services.AddScoped<ICommandHandler<TestRequest>>(_ => handler);
        services.AddScoped<ICommandHandler<TestRequest, string>>(_ => handler);
        services.AddScoped<IQueryHandler<TestRequest, string>>(_ => handler);
        foreach (var validator in validators)
        {
            services.AddScoped<IValidator<TestRequest>>(_ => validator);
        }

        services.AddValidationDecorators();
        if (logs is not null)
        {
            var loggerFactory = ILoggerFactory.Mock();
            loggerFactory.CreateLogger(Any()).Returns(logs);
            services.AddLogging();
            services.AddSingleton(loggerFactory.Object);
            services.AddLoggingDecorators();
        }
        return services.BuildServiceProvider();
    }

    public static IEnumerable<
        Func<Func<IServiceProvider, TestRequest, CancellationToken, Task<Result>>>
    > HandleMethodTestData()
    {
        yield return () =>
            async (services, request, token) =>
                await services
                    .GetRequiredService<ICommandHandler<TestRequest>>()
                    .Handle(request, token);
        yield return () =>
            async (services, request, token) =>
                await services
                    .GetRequiredService<ICommandHandler<TestRequest, string>>()
                    .Handle(request, token);
        yield return () =>
            async (services, request, token) =>
                await services
                    .GetRequiredService<IQueryHandler<TestRequest, string>>()
                    .Handle(request, token);
    }

    public static IEnumerable<
        Func<IServiceProvider, TestRequest, CancellationToken, Task<Result>>
    > HandleMethodMatrixData() => HandleMethodTestData().Select(factory => factory());

    public sealed record TestRequest(string? Username, string? Password = null)
        : ICommand,
            ICommand<string>,
            IQuery<string>;

    protected abstract class TestHandlerBase(bool failure = false)
        : ICommandHandler<TestRequest>,
            ICommandHandler<TestRequest, string>,
            IQueryHandler<TestRequest, string>
    {
        public Result<string> Result { get; } =
            failure
                ? Result<string>.Failure(TestError.Conflict)
                : Result<string>.Success("Handled");

        public int Calls { get; private set; }
        public TestRequest? Request { get; private set; }
        public CancellationToken Token { get; private set; }

        public Task<Result<string>> Handle(TestRequest request, CancellationToken cancellationToken)
        {
            Calls++;
            Request = request;
            Token = cancellationToken;
            OnHandle(cancellationToken);
            return Task.FromResult(Result);
        }

        protected virtual void OnHandle(CancellationToken cancellationToken) { }

        async Task<Result> ICommandHandler<TestRequest>.Handle(
            TestRequest command,
            CancellationToken cancellationToken
        ) => await Handle(command, cancellationToken);
    }
}
