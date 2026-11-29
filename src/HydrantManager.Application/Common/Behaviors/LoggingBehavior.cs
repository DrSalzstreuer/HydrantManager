using Mediator;
using Microsoft.Extensions.Logging;

namespace HydrantManager.Application.Common.Behaviors;

public sealed class LoggingBehavior<TMessage, TResponse>(
    ILogger<LoggingBehavior<TMessage, TResponse>> logger)
    : IPipelineBehavior<TMessage, TResponse>
    where TMessage : IMessage
{
    public async ValueTask<TResponse> Handle(
        TMessage message,
        MessageHandlerDelegate<TMessage, TResponse> next,
        CancellationToken cancellationToken)
    {
        var messageName = typeof(TMessage).Name;
        logger.LogDebug("Handling CQRS message {MessageName}", messageName);
        var response = await next(message, cancellationToken);
        logger.LogDebug("Handled CQRS message {MessageName}", messageName);
        return response;
    }
}
