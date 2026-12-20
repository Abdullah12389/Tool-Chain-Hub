using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using toolhub.Data;

namespace toolhub.Authorization;

public class ContributorAccessHandler : AuthorizationHandler<ContributorAccessRequirement>
{
    private readonly IServiceScopeFactory _scopeFactory;

    public ContributorAccessHandler(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        ContributorAccessRequirement requirement)
    {
        string? userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return;
        }

        if (context.User.IsInRole("Admin"))
        {
            context.Succeed(requirement);
            return;
        }

        if (context.Resource is not HttpContext httpContext)
        {
            return;
        }

        if (!TryExtractWorkflowId(httpContext, out int workflowId))
        {
            return;
        }

        // Support explicit ContributorAccess claim if issued (format: "<workflowId>:<AccessLevel>")
        var claimValue = context.User.FindFirst("ContributorAccess")?.Value;
        if (!string.IsNullOrEmpty(claimValue))
        {
            var parts = claimValue.Split(':', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 2
                && int.TryParse(parts[0], out int claimWfId)
                && claimWfId == workflowId
                && Enum.TryParse<ContributorAccessLevel>(parts[1], true, out var claimLevel)
                && (claimLevel == ContributorAccessLevel.Owner || requirement.AllowedLevels.Contains(claimLevel)))
            {
                context.Succeed(requirement);
                return;
            }
        }

        using var scope = _scopeFactory.CreateScope();
        var contributorsRepo = scope.ServiceProvider.GetRequiredService<IContributorsRepository>();
        var workflowRepo = scope.ServiceProvider.GetRequiredService<IWorkflowRepository>();

        var workflow = await workflowRepo.GetByIdAsync(workflowId);
        if (workflow == null)
        {
            return;
        }

        if (workflow.UserId == userId)
        {
            context.Succeed(requirement);
            return;
        }

        var contributor = await contributorsRepo.GetByUserAndWorkflowAsync(userId, workflowId);
        if (contributor != null &&
            (contributor.AccessLevel == ContributorAccessLevel.Owner ||
             requirement.AllowedLevels.Contains(contributor.AccessLevel)))
        {
            context.Succeed(requirement);
        }
    }

    private static bool TryExtractWorkflowId(HttpContext httpContext, out int workflowId)
    {
        workflowId = 0;
        var routeValues = httpContext.Request.RouteValues;
        if (routeValues.TryGetValue("workflowId", out var rWf) && int.TryParse(rWf?.ToString(), out workflowId))
            return true;
        if (routeValues.TryGetValue("wid", out var rWid) && int.TryParse(rWid?.ToString(), out workflowId))
            return true;

        var query = httpContext.Request.Query;
        if (query.TryGetValue("workflowId", out var qWf) && int.TryParse(qWf.ToString(), out workflowId))
            return true;
        if (query.TryGetValue("wid", out var qWid) && int.TryParse(qWid.ToString(), out workflowId))
            return true;

        if (httpContext.Request.HasFormContentType)
        {
            var form = httpContext.Request.Form;
            if (form.TryGetValue("workflowId", out var fWf) && int.TryParse(fWf.ToString(), out workflowId))
                return true;
            if (form.TryGetValue("wid", out var fWid) && int.TryParse(fWid.ToString(), out workflowId))
                return true;
        }

        return false;
    }
}
