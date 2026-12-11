using Dapper;
using toolhub.Data;

namespace toolhub.Tests;

public class RepositoryTests
{
    [Fact]
    public void GenericRepository_IsSimpleType_IncludesEnums()
    {
        using var db = new SqliteDbFixture();
        var repo = new GenericRepository<Workflow>(db.Connection);

        Assert.True(repo.IsSimpleType(typeof(Visibility)));
        Assert.True(repo.IsSimpleType(typeof(Status)));
        Assert.True(repo.IsSimpleType(typeof(DateTime?)));
        Assert.False(repo.IsSimpleType(typeof(ApplicationUser)));
    }

    [Fact]
    public async Task ToolRepository_CrudSearchAndLinks_WorkCorrectly()
    {
        using var db = new SqliteDbFixture();
        var repo = new ToolRepository(db.Connection);

        await repo.AddAsync(new Tool
        {
            Name = "Docker",
            Description = "Container platform",
            Url = "https://docker.com",
            UserId = "user-1",
            IsVerified = true,
            CreatedAt = DateTime.UtcNow
        });

        await repo.AddAsync(new Tool
        {
            Name = "Postman",
            Description = "API testing client",
            Url = "https://postman.com",
            UserId = "user-2",
            IsVerified = false,
            CreatedAt = DateTime.UtcNow
        });

        Assert.Equal(2, await repo.GetCountAsync());

        var searchDocker = (await repo.SearchAsync("Dock")).ToList();
        Assert.Single(searchDocker);
        Assert.Equal("Docker", searchDocker[0].Name);

        var user1Tools = (await repo.GetByUserIdAsync("user-1")).ToList();
        Assert.Single(user1Tools);

        // Link tool 1 to workflow and upvote, then DeleteToolLinks
        db.Connection.Execute("INSERT INTO ToolWorkflow (ToolId, WorkflowId) VALUES (1, 99)");
        db.Connection.Execute("INSERT INTO ToolUpvotes (UserId, ToolId) VALUES ('user-2', 1)");

        var deletedLinks = await repo.DeleteToolLinks(1);
        Assert.True(deletedLinks);
        Assert.True(await repo.DeleteAsync(1));
        Assert.Equal(1, await repo.GetCountAsync());
    }

    [Fact]
    public async Task WorkflowRepository_VisibilitySearchAndStats_WorkCorrectly()
    {
        using var db = new SqliteDbFixture();
        var repo = new WorkflowRepository(db.Connection);

        await repo.AddAsync(new Workflow
        {
            Title = "Private Pipeline",
            Description = "Secret CI/CD",
            UserId = "user-1",
            Visibility = Visibility.PRIVATE,
            CreatedAt = DateTime.UtcNow,
            GraphJson = "{}"
        });

        await repo.AddAsync(new Workflow
        {
            Title = "Public K8s Deploy",
            Description = "Kubernetes workflow",
            UserId = "user-2",
            Visibility = Visibility.PUBLIC,
            CreatedAt = DateTime.UtcNow,
            GraphJson = "{}"
        });

        var publicWorkflows = (await repo.GetPublicAsync()).ToList();
        Assert.Single(publicWorkflows);
        Assert.Equal("Public K8s Deploy", publicWorkflows[0].Title);

        var searchPrivate = (await repo.SearchPublicAsync("Private")).ToList();
        Assert.Empty(searchPrivate);

        var user1Workflows = (await repo.GetByUserIdAsync("user-1")).ToList();
        Assert.Single(user1Workflows);
        Assert.Equal(Visibility.PRIVATE, user1Workflows[0].Visibility);

        Assert.Equal(1, await repo.GetPublicCountAsync());
        Assert.Equal(2, await repo.GetContributorCountAsync());

        // UpdateWorkflowWithToolsAsync
        var wf = user1Workflows[0];
        wf.Visibility = Visibility.PUBLIC;
        var updated = await repo.UpdateWorkflowWithToolsAsync(new List<int> { 10, 20 }, wf);
        Assert.True(updated);
        Assert.Equal(2, await repo.GetPublicCountAsync());

        // DeleteWorkflowlinks
        Assert.True(await repo.DeleteWorkflowlinks(wf.Id));
        Assert.Equal(1, await repo.GetPublicCountAsync());
    }

    [Fact]
    public async Task IssueRepository_EnforcesStrictStatusTransitionsAndDates()
    {
        using var db = new SqliteDbFixture();
        var repo = new IssueReposiory(db.Connection);

        await repo.AddAsync(new Issue
        {
            Title = "Broken node",
            Desciption = "Node fails to connect",
            UserId = "user-2",
            WorkflowId = 1,
            Status = Status.INITIATED,
            CreatedAt = DateTime.UtcNow
        });

        var issues = (await repo.GetByWorkflowIdAsync(1)).ToList();
        Assert.Single(issues);
        Assert.Equal("bob", issues[0].UserName);
        int issueId = issues[0].Id;

        // Cannot jump directly from Initiated -> Resolved
        Assert.False(await repo.ChangeStatus(issueId, "Resolved"));

        // Initiated -> InProgress succeeds and sets StartedAt
        Assert.True(await repo.ChangeStatus(issueId, "InProgress"));
        var inProgress = await repo.GetByIdAsync(issueId);
        Assert.Equal(Status.INPROGRESS, inProgress!.Status);
        Assert.NotNull(inProgress.StartedAt);
        Assert.Null(inProgress.ResolvedAt);

        // Cannot revert InProgress -> Initiated
        Assert.False(await repo.ChangeStatus(issueId, "Initiated"));

        // InProgress -> Resolved succeeds and sets ResolvedAt
        Assert.True(await repo.ChangeStatus(issueId, "Resolved"));
        var resolved = await repo.GetByIdAsync(issueId);
        Assert.Equal(Status.RESOLVED, resolved!.Status);
        Assert.NotNull(resolved.ResolvedAt);

        // Cannot revert or change once Resolved
        Assert.False(await repo.ChangeStatus(issueId, "InProgress"));
        Assert.False(await repo.ChangeStatus(issueId, "Initiated"));
    }

    [Fact]
    public async Task UpvoteRepositories_ReturnAccurateCounts()
    {
        using var db = new SqliteDbFixture();
        var toolRepo = new ToolRepository(db.Connection);
        var wfRepo = new WorkflowRepository(db.Connection);
        var toolUpvoteRepo = new ToolUpvoteRepostiory(db.Connection);
        var wfUpvoteRepo = new WorkflowUpvoteRepository(db.Connection);

        await toolRepo.AddAsync(new Tool { Name = "T1", Description = "D", Url = "https://t.com", UserId = "user-1", CreatedAt = DateTime.UtcNow });
        await wfRepo.AddAsync(new Workflow { Title = "W1", Description = "D", UserId = "user-1", Visibility = Visibility.PUBLIC, CreatedAt = DateTime.UtcNow, GraphJson = "{}" });

        await toolUpvoteRepo.AddAsync(new ToolUpvote { ToolId = 1, UserId = "user-2" });
        await wfUpvoteRepo.AddAsync(new WorkflowUpvote { WorkflowId = 1, UserId = "user-2" });

        Assert.Equal(1, await toolUpvoteRepo.GetToolUpvoteCount(1));
        Assert.Equal(1, await wfUpvoteRepo.GetWorkflowUpvoteCount(1));

        Assert.Equal(1, await toolUpvoteRepo.GetUpvotesReceivedCountAsync("user-1"));
        Assert.Equal(1, await wfUpvoteRepo.GetUpvotesReceivedCountAsync("user-1"));
        Assert.Equal(0, await toolUpvoteRepo.GetUpvotesGivenCountAsync("user-1"));

        Assert.Equal(1, await toolUpvoteRepo.GetUpvotesGivenCountAsync("user-2"));
        Assert.Equal(1, await wfUpvoteRepo.GetUpvotesGivenCountAsync("user-2"));
    }

    [Fact]
    public async Task NotificationRepository_ReadUnreadAndCounts_WorkCorrectly()
    {
        using var db = new SqliteDbFixture();
        var repo = new NotificationRepository(db.Connection);

        await repo.AddAsync(new Notification { UserId = "user-1", Content = "Tool verified", IsRead = false, CreatedAt = DateTime.UtcNow });
        await repo.AddAsync(new Notification { UserId = "user-1", Content = "Issue resolved", IsRead = false, CreatedAt = DateTime.UtcNow });

        Assert.Equal(2, await repo.GetUnreadCountAsync("user-1"));

        var items = (await repo.GetByUserIdAsync("user-1")).ToList();
        Assert.Equal(2, items.Count);

        Assert.True(await repo.MarkAsReadAsync(items[0].Id, "user-1"));
        Assert.Equal(1, await repo.GetUnreadCountAsync("user-1"));

        Assert.True(await repo.MarkAsUnreadAsync(items[0].Id, "user-1"));
        Assert.Equal(2, await repo.GetUnreadCountAsync("user-1"));

        Assert.True(await repo.MarkAllAsReadAsync("user-1"));
        Assert.Equal(0, await repo.GetUnreadCountAsync("user-1"));
    }
}
