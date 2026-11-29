using FluentValidation;
using HydrantManager.Application.Common.Behaviors;
using HydrantManager.Application.Features.Hydrants.Mappings;
using Mediator;
using Microsoft.Extensions.DependencyInjection;

namespace HydrantManager.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddMediator(options =>
        {
            options.ServiceLifetime = ServiceLifetime.Scoped;
        });

        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

        services.AddSingleton<HydrantMapper>();

        return services;
    }
}
