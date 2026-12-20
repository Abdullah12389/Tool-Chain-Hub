using Microsoft.AspNetCore.Authorization;
using toolhub.Data;

namespace toolhub.Authorization;

public class ContributorAccessRequirement : IAuthorizationRequirement
{
    public IReadOnlyCollection<ContributorAccessLevel> AllowedLevels { get; }

    public ContributorAccessRequirement(params ContributorAccessLevel[] allowedLevels)
    {
        AllowedLevels = allowedLevels;
    }
}
