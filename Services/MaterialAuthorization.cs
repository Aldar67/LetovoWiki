using System.Security.Claims;
using LetovoWiki.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;

namespace LetovoWiki.Services;

public static class MaterialOperations
{
    public static readonly OperationAuthorizationRequirement Edit = new() { Name = nameof(Edit) };
}

/// <summary>Редактировать/удалять материал может его автор или администратор.</summary>
public class MaterialOwnerHandler : AuthorizationHandler<OperationAuthorizationRequirement, IOwnedMaterial>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context, OperationAuthorizationRequirement requirement, IOwnedMaterial material)
    {
        var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (context.User.IsInRole("Admin") || (userId is not null && userId == material.AuthorId))
            context.Succeed(requirement);
        return Task.CompletedTask;
    }
}
