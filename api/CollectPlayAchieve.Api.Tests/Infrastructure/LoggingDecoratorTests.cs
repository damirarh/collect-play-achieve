using CollectPlayAchieve.Api.Infrastructure;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CollectPlayAchieve.Api.Tests.Infrastructure;

internal sealed class LoggingDecoratorTests : DecoratorTestsBase
{
    [Test]
    [MatrixDataSource]
    public async Task Handle_LogsResultAndPreservesInvocation(
        [MatrixMethod<DecoratorTestsBase>(nameof(HandleMethodMatrixData))]
            Func<IServiceProvider, TestRequest, CancellationToken, Task<Result>> handle,
        [Matrix(false, true)] bool failure
    )
    {
        var handler = new TestHandler(failure);
        var logs = Mock.Logger();
        await using var services = CreateServices(handler, logs);
        using var cancellation = new CancellationTokenSource();
        var request = new TestRequest("private password");

        var result = await handle(services, request, cancellation.Token);

        await Assert.That(result).IsSameReferenceAs(handler.Result);
        await Assert.That(handler.Calls).IsEqualTo(1);
        await Assert.That(handler.Request).IsSameReferenceAs(request);
        await Assert.That(handler.Token).IsEqualTo(cancellation.Token);
        await Assert.That(logs.Entries).Count().IsEqualTo(2);
        await Assert.That(logs.Entries[0].LogLevel).IsEqualTo(LogLevel.Information);
        await Assert.That(logs.Entries[0].Properties["Request"]).IsEqualTo(nameof(TestRequest));
        await Assert
            .That(logs.Entries[1].LogLevel)
            .IsEqualTo(failure ? LogLevel.Error : LogLevel.Information);
        await Assert.That(logs.Entries[1].Properties["Request"]).IsEqualTo(nameof(TestRequest));
        await Assert
            .That(logs.Entries[0].Message)
            .DoesNotContain("private password", StringComparison.Ordinal);
        await Assert
            .That(logs.Entries[1].Message)
            .DoesNotContain("private password", StringComparison.Ordinal);
        if (failure)
        {
            await Assert.That(logs.Entries[1].Properties["Error"]).IsSameReferenceAs(result.Error);
        }
    }

    [Test]
    [MethodDataSource(typeof(DecoratorTestsBase), nameof(HandleMethodTestData))]
    public async Task InvalidRequest_LogsValidationFailureWithoutInvokingHandler(
        Func<IServiceProvider, TestRequest, CancellationToken, Task<Result>> handle
    )
    {
        var handler = new TestHandler();
        var logs = Mock.Logger();
        var validator = new InlineValidator<TestRequest>();
        validator.RuleFor(request => request.Username).NotEmpty();
        await using var services = CreateServices(handler, logs, validator);

        var result = await handle(services, new TestRequest(""), CancellationToken.None);

        await Assert.That(result.IsFailure).IsTrue();
        await Assert.That(handler.Calls).IsEqualTo(0);
        await Assert.That(logs.Entries).Count().IsEqualTo(2);
        await Assert.That(logs.Entries[1].LogLevel).IsEqualTo(LogLevel.Error);
        await Assert.That(logs.Entries[1].Properties["Error"]).IsSameReferenceAs(result.Error);
        await Assert.That(result.Error.ValidationErrors!.ContainsKey("username")).IsTrue();
    }

    [Test]
    [MethodDataSource(typeof(DecoratorTestsBase), nameof(HandleMethodTestData))]
    public async Task HandlerException_IsLoggedAndPropagates(
        Func<IServiceProvider, TestRequest, CancellationToken, Task<Result>> handle
    )
    {
        var exception = new InvalidOperationException("Handler failed.");
        var handler = new TestHandler(exception: exception);
        var logs = Mock.Logger();
        await using var services = CreateServices(handler, logs);

        var thrown = await AssertHandlerException(services, handle);
        await Assert.That(thrown).IsSameReferenceAs(exception);
        await AssertExceptionLog(logs, exception);
        await Assert
            .That(logs.Entries)
            .DoesNotContain(entry =>
                entry.Message.Contains("private password", StringComparison.Ordinal)
            );
        return;

        static async Task<InvalidOperationException?> AssertHandlerException(
            IServiceProvider services,
            Func<IServiceProvider, TestRequest, CancellationToken, Task<Result>> handleFunc
        )
        {
            return await Assert
                .That(async () =>
                    await handleFunc(
                        services,
                        new TestRequest("private password"),
                        CancellationToken.None
                    )
                )
                .Throws<InvalidOperationException>();
        }
    }

    [Test]
    public async Task SynchronousHandlerException_IsLoggedAndPropagates()
    {
        var exception = new InvalidOperationException("Handler failed synchronously.");
        var logger = Mock.Logger<LoggingDecorator.QueryHandler<TestRequest, string>>();
        var decorator = new LoggingDecorator.QueryHandler<TestRequest, string>(
            new SynchronousFailingHandler(exception),
            logger
        );

        var thrown = await Assert
            .That(async () =>
                await decorator.Handle(new TestRequest("value"), CancellationToken.None)
            )
            .Throws<InvalidOperationException>();

        await Assert.That(thrown).IsSameReferenceAs(exception);
        await AssertExceptionLog(logger, exception);
    }

    [Test]
    [MethodDataSource(typeof(DecoratorTestsBase), nameof(HandleMethodTestData))]
    public async Task Cancellation_IsLoggedAndPropagates(
        Func<IServiceProvider, TestRequest, CancellationToken, Task<Result>> handle
    )
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();
        var handler = new TestHandler();
        var logs = Mock.Logger();
        await using var services = CreateServices(handler, logs);

        var thrown = await AssertCancellationException(services, handle, cancellation.Token);
        await Assert.That(thrown!.CancellationToken).IsEqualTo(cancellation.Token);
        await AssertExceptionLog(logs, thrown);
        return;

        static async Task<OperationCanceledException?> AssertCancellationException(
            IServiceProvider services,
            Func<IServiceProvider, TestRequest, CancellationToken, Task<Result>> handleFunc,
            CancellationToken cancellationToken
        )
        {
            return await Assert
                .That(async () =>
                    await handleFunc(services, new TestRequest("value"), cancellationToken)
                )
                .Throws<OperationCanceledException>();
        }
    }

    [Test]
    [MethodDataSource(typeof(DecoratorTestsBase), nameof(HandleMethodTestData))]
    public async Task ValidatorException_IsLoggedAndPropagatesWithoutInvokingHandler(
        Func<IServiceProvider, TestRequest, CancellationToken, Task<Result>> handle
    )
    {
        var exception = new InvalidOperationException("Validator failed.");
        var handler = new TestHandler();
        var logs = Mock.Logger();
        var validator = new InlineValidator<TestRequest>();
        validator
            .RuleFor(request => request.Username)
            .MustAsync((_, _) => Task.FromException<bool>(exception));
        await using var services = CreateServices(handler, logs, validator);

        var thrown = await AssertValidatorException(services, handle);

        await Assert.That(thrown).IsSameReferenceAs(exception);
        await Assert.That(handler.Calls).IsEqualTo(0);
        await AssertExceptionLog(logs, exception);
        return;

        static async Task<InvalidOperationException?> AssertValidatorException(
            IServiceProvider services,
            Func<IServiceProvider, TestRequest, CancellationToken, Task<Result>> handleFunc
        )
        {
            return await Assert
                .That(async () =>
                    await handleFunc(services, new TestRequest("value"), CancellationToken.None)
                )
                .Throws<InvalidOperationException>();
        }
    }

    [Test]
    [MethodDataSource(typeof(DecoratorTestsBase), nameof(HandleMethodTestData))]
    public async Task HandlerException_LogsCorrectKind(
        Func<IServiceProvider, TestRequest, CancellationToken, Task<Result>> handle
    )
    {
        var exception = new InvalidOperationException("Handler failed.");
        var handler = new TestHandler(exception: exception);
        var logs = Mock.Logger();
        await using var services = CreateServices(handler, logs);

        await AssertHandlerException(services, handle);

        await Assert
            .That(logs.Entries[1].Properties["Kind"])
            .IsEqualTo(logs.Entries[0].Properties["Kind"]);
        return;

        static async Task AssertHandlerException(
            IServiceProvider services,
            Func<IServiceProvider, TestRequest, CancellationToken, Task<Result>> handleFunc
        )
        {
            await Assert
                .That(async () =>
                    await handleFunc(services, new TestRequest("value"), CancellationToken.None)
                )
                .Throws<InvalidOperationException>();
        }
    }

    private static async Task AssertExceptionLog(
        TUnit.Mocks.Logging.MockLogger logs,
        Exception exception
    )
    {
        await Assert.That(logs.Entries).Count().IsEqualTo(2);
        await Assert.That(logs.Entries[1].LogLevel).IsEqualTo(LogLevel.Error);
        await Assert.That(logs.Entries[1].Exception).IsSameReferenceAs(exception);
        await Assert.That(logs.Entries[1].Properties["Request"]).IsEqualTo(nameof(TestRequest));
        await Assert
            .That(logs.Entries[1].Properties["Kind"])
            .IsEqualTo(logs.Entries[0].Properties["Kind"]);
    }

    [Test]
    public async Task HandlerScanning_ExcludesDecoratorClasses()
    {
        var services = new ServiceCollection();
        services.Scan(scan => scan.FromAssemblyOf<ICommand>().AddHandlerClasses());

        await Assert
            .That(services)
            .DoesNotContain(descriptor =>
                descriptor.ImplementationType?.DeclaringType == typeof(LoggingDecorator)
            );
        await Assert.That(services.Count).IsGreaterThan(0);
    }

    private sealed class TestHandler(bool failure = false, Exception? exception = null)
        : TestHandlerBase(failure)
    {
        protected override void OnHandle(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (exception is not null)
            {
                throw exception;
            }
        }
    }

    private sealed class SynchronousFailingHandler(Exception exception)
        : IQueryHandler<TestRequest, string>
    {
        public Task<Result<string>> Handle(
            TestRequest query,
            CancellationToken cancellationToken
        ) => throw exception;
    }
}
