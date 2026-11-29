using HydrantManager.Application.Common.Interfaces;
using HydrantManager.Application.Features.Hydrants.Commands;
using HydrantManager.Domain.Common;
using HydrantManager.Domain.Enums;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace HydrantManager.Application.Tests;

public sealed class ValidationBehaviorTests
{
    /// <summary>Prüft, ob ungültige Commands über ValidationBehavior ein Validation-Result ohne Exception liefern.</summary>
    [Fact(DisplayName = "Gibt bei ungültigem Command Result.Failure statt Exception zurück")]
    public async Task Invalid_Command_Should_Return_Validation_Failure_Without_Throwing()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<TestApplicationDbContext>(o =>
            o.UseInMemoryDatabase(Guid.NewGuid().ToString()));
        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<TestApplicationDbContext>());
        services.AddSingleton<ICurrentUserService, TestCurrentUserService>();
        services.AddSingleton<IDateTimeProvider, TestDateTimeProvider>();
        services.AddSingleton<IConcurrencyNotificationService, NoOpConcurrencyNotificationService>();
        services.AddApplication();

        await using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        var invalidCommand = new CreateHydrantCommand(
            "",
            HydrantType.Underground,
            HydrantStatus.Operational,
            999m,
            13.4m,
            null,
            null,
            null,
            null,
            null);

        var result = await mediator.Send(invalidCommand);

        result.IsFailure.ShouldBeTrue();
        result.Error.Type.ShouldBe(ErrorType.Validation);
        result.Error.ValidationErrors.ShouldNotBeNull();
        result.Error.ValidationErrors.ContainsKey(nameof(CreateHydrantCommand.Number)).ShouldBeTrue();
        result.Error.ValidationErrors.ContainsKey(nameof(CreateHydrantCommand.Latitude)).ShouldBeTrue();
    }
}
