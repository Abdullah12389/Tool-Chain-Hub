using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace toolhub.Data;

public static class DatabaseSeeder
{
    private const string SeedUserEmail = "registry@toolhub.dev";

    private sealed class ToolSeedItem
    {
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;
        public bool IsVerified { get; set; }
    }

    private sealed class WorkflowSeedItem
    {
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public bool IsVerified { get; set; }
        public string Visibility { get; set; } = "PUBLIC";
        public List<string> ToolNames { get; set; } = new();
    }

    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var provider = scope.ServiceProvider;
        var logger = provider.GetRequiredService<ILoggerFactory>().CreateLogger("DatabaseSeeder");

        var context = provider.GetRequiredService<ApplicationDbContext>();
        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = provider.GetRequiredService<RoleManager<IdentityRole>>();
        var env = provider.GetRequiredService<IHostEnvironment>();

        try
        {
            await context.Database.MigrateAsync();

            await EnsureRolesAsync(roleManager);

            var seedUser = await EnsureSeedUserAsync(userManager, logger);
            if (seedUser == null)
            {
                return;
            }

            string seedDir = Path.Combine(env.ContentRootPath, "Data", "Seed");
            string toolsPath = Path.Combine(seedDir, "tools.json");
            string workflowsPath = Path.Combine(seedDir, "workflows.json");

            if (File.Exists(toolsPath))
            {
                await SeedToolsAsync(context, seedUser.Id, toolsPath, logger);
            }

            if (File.Exists(workflowsPath))
            {
                await SeedWorkflowsAsync(context, seedUser.Id, workflowsPath, logger);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while seeding the database.");
        }
    }

    private static async Task EnsureRolesAsync(RoleManager<IdentityRole> roleManager)
    {
        string[] roles = ["User", "Admin", "Collaborator"];
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }
    }

    private static async Task<ApplicationUser?> EnsureSeedUserAsync(
        UserManager<ApplicationUser> userManager,
        ILogger logger)
    {
        var user = await userManager.FindByEmailAsync(SeedUserEmail);
        if (user != null)
        {
            return user;
        }

        user = new ApplicationUser
        {
            UserName = SeedUserEmail,
            Email = SeedUserEmail,
            EmailConfirmed = true,
            Bio = "Official Tool-Chain-Hub registry curator.",
            GithubProfileUrl = "https://github.com/tool-chain-hub"
        };

        var result = await userManager.CreateAsync(user, "ToolHubRegistry#2026!");
        if (!result.Succeeded)
        {
            logger.LogWarning("Could not create seed user: {Errors}",
                string.Join(", ", result.Errors.Select(e => e.Description)));
            return null;
        }

        return user;
    }

    private static async Task SeedToolsAsync(
        ApplicationDbContext context,
        string userId,
        string toolsPath,
        ILogger logger)
    {
        var json = await File.ReadAllTextAsync(toolsPath);
        var items = JsonSerializer.Deserialize<List<ToolSeedItem>>(json) ?? new List<ToolSeedItem>();
        if (items.Count == 0) return;

        var existingNames = (await context.Tools
            .AsNoTracking()
            .Select(t => t.Name)
            .ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var now = DateTime.UtcNow;
        var toAdd = new List<Tool>();

        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            if (string.IsNullOrWhiteSpace(item.Name) || existingNames.Contains(item.Name))
            {
                continue;
            }

            existingNames.Add(item.Name);
            toAdd.Add(new Tool
            {
                Name = item.Name.Trim(),
                Description = item.Description.Trim(),
                Url = item.Url.Trim(),
                IsVerified = item.IsVerified,
                UserId = userId,
                CreatedAt = now.AddMinutes(-(items.Count - i))
            });
        }

        if (toAdd.Count > 0)
        {
            await context.Tools.AddRangeAsync(toAdd);
            await context.SaveChangesAsync();
            logger.LogInformation("Seeded {Count} developer tools.", toAdd.Count);
        }
    }

    private static async Task SeedWorkflowsAsync(
        ApplicationDbContext context,
        string userId,
        string workflowsPath,
        ILogger logger)
    {
        var json = await File.ReadAllTextAsync(workflowsPath);
        var items = JsonSerializer.Deserialize<List<WorkflowSeedItem>>(json) ?? new List<WorkflowSeedItem>();
        if (items.Count == 0) return;

        var toolsByName = (await context.Tools
            .AsNoTracking()
            .ToListAsync())
            .GroupBy(t => t.Name, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        var existingTitles = (await context.Workflows
            .AsNoTracking()
            .Select(w => w.Title)
            .ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var now = DateTime.UtcNow;
        int seededCount = 0;

        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            if (string.IsNullOrWhiteSpace(item.Title) || existingTitles.Contains(item.Title))
            {
                continue;
            }

            var linkedTools = item.ToolNames
                .Where(name => toolsByName.ContainsKey(name))
                .Select(name => toolsByName[name])
                .DistinctBy(t => t.Id)
                .ToList();

            var visibility = string.Equals(item.Visibility, "PRIVATE", StringComparison.OrdinalIgnoreCase)
                ? Visibility.PRIVATE
                : Visibility.PUBLIC;

            var workflow = new Workflow
            {
                Title = item.Title.Trim(),
                Description = item.Description.Trim(),
                IsVerified = item.IsVerified,
                Visibility = visibility,
                UserId = userId,
                CreatedAt = now.AddHours(-(items.Count - i)),
                GraphJson = BuildDrawflowGraphJson(linkedTools)
            };

            context.Workflows.Add(workflow);
            await context.SaveChangesAsync();

            if (linkedTools.Count > 0)
            {
                var toolWorkflows = linkedTools.Select(t => new ToolWorkflow
                {
                    WorkflowId = workflow.Id,
                    ToolId = t.Id
                });
                await context.ToolWorkflow.AddRangeAsync(toolWorkflows);
            }

            context.Contributers.Add(new Contributer
            {
                WorkflowId = workflow.Id,
                UserId = userId,
                Role = Role.Owner
            });

            await context.SaveChangesAsync();
            existingTitles.Add(workflow.Title);
            seededCount++;
        }

        if (seededCount > 0)
        {
            logger.LogInformation("Seeded {Count} workflows with tool links.", seededCount);
        }
    }

    private static string BuildDrawflowGraphJson(IReadOnlyList<Tool> tools)
    {
        var nodes = new Dictionary<string, object>();

        var startOutputs = tools.Count > 0
            ? new Dictionary<string, object>
            {
                ["output_1"] = new
                {
                    connections = new[] { new { node = "2", output = "input_1" } }
                }
            }
            : new Dictionary<string, object>
            {
                ["output_1"] = new { connections = Array.Empty<object>() }
            };

        nodes["1"] = new
        {
            id = 1,
            name = "start",
            data = new { },
            @class = "start-node",
            html = "<div class=\"tool-node-card p-2\"><div class=\"d-flex justify-content-between align-items-center mb-1\"><span class=\"fw-bold\">Start</span></div></div>",
            typenode = false,
            inputs = new Dictionary<string, object>(),
            outputs = startOutputs,
            pos_x = 60,
            pos_y = 180
        };

        for (int idx = 0; idx < tools.Count; idx++)
        {
            var tool = tools[idx];
            int nodeId = idx + 2;
            string prevNodeId = (nodeId - 1).ToString();
            bool hasNext = idx < tools.Count - 1;

            string safeName = WebUtility.HtmlEncode(tool.Name);
            string safeUrl = WebUtility.HtmlEncode(tool.Url);
            string html = $"<div class=\"tool-node-card p-2\"><div class=\"d-flex justify-content-between align-items-center mb-1\"><span class=\"fw-bold\">{safeName}</span></div><a href=\"{safeUrl}\" target=\"_blank\" rel=\"noopener noreferrer\" class=\"small\">Go To</a></div>";

            var inputs = new Dictionary<string, object>
            {
                ["input_1"] = new
                {
                    connections = new[] { new { node = prevNodeId, input = "output_1" } }
                }
            };

            var outputs = hasNext
                ? new Dictionary<string, object>
                {
                    ["output_1"] = new
                    {
                        connections = new[] { new { node = (nodeId + 1).ToString(), output = "input_1" } }
                    }
                }
                : new Dictionary<string, object>
                {
                    ["output_1"] = new { connections = Array.Empty<object>() }
                };

            nodes[nodeId.ToString()] = new
            {
                id = nodeId,
                name = "tool",
                data = new { toolId = tool.Id.ToString() },
                @class = "tool-node",
                html,
                typenode = false,
                inputs,
                outputs,
                pos_x = 60 + ((idx + 1) * 260),
                pos_y = 180
            };
        }

        var payload = new
        {
            drawflow = new
            {
                Home = new
                {
                    data = nodes
                }
            }
        };

        return JsonSerializer.Serialize(payload);
    }
}
