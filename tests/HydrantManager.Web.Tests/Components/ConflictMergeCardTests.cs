using Bunit;
using HydrantManager.Domain.Common;
using HydrantManager.Web.Components.Shared;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace HydrantManager.Web.Tests.Components;

public sealed class ConflictMergeCardTests : BunitContext
{
    public ConflictMergeCardTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddTelerikBlazor();
    }

    /// <summary>Prüft, ob die ConflictMergeCard ohne Konflikt keinen HTML-Inhalt rendert.</summary>
    [Fact(DisplayName = "Rendert ohne aktiven Konflikt keinen Inhalt")]
    public void Should_Render_Empty_When_Conflict_Is_Null()
    {
        var cut = Render<ConflictMergeCard>(parameters => parameters
            .Add(p => p.Conflict, null));

        cut.Markup.Trim().ShouldBeEmpty();
    }

    /// <summary>Prüft, ob Konfliktfelder gerendert und der Reload-Callback beim Klick ausgelöst wird.</summary>
    [Fact(DisplayName = "Zeigt Feldkonflikte an und löst DB-Reload-Callback per Klick aus")]
    public async Task Should_Render_Conflicts_And_Invoke_Reload_Callback()
    {
        var reloadInvoked = false;
        var conflict = new ConcurrencyConflict(
            Guid.NewGuid(),
            "AQID",
            [new FieldConflict("Street", "Altstraße 1", "Neustraße 2", "DB-Straße 3")]);

        var cut = Render<ConflictMergeCard>(parameters => parameters
            .Add(p => p.Conflict, conflict)
            .Add(p => p.OnReloadFromDatabase, () =>
            {
                reloadInvoked = true;
            }));

        cut.Markup.ShouldContain("Bearbeitungskonflikt erkannt");
        cut.Markup.ShouldContain("Street");
        cut.Markup.ShouldContain("Altstraße 1");
        cut.Markup.ShouldContain("Neustraße 2");
        cut.Markup.ShouldContain("DB-Straße 3");

        var reloadButton = cut.FindAll("button").First(b => b.TextContent.Contains("DB-Stand neu laden", StringComparison.Ordinal));
        await reloadButton.ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

        reloadInvoked.ShouldBeTrue();
    }
}
