using HydrantManager.Application.Common.Interfaces;

namespace HydrantManager.Application.Tests;

internal sealed class TestCurrentUserService : ICurrentUserService
{
    public Guid? UserId => Guid.Parse("11111111-1111-1111-1111-111111111111");
    public string? UserName => "tester@hydrantmanager.local";
    public bool IsAuthenticated => true;
    public bool HasPermission(string permission) => true;
}
