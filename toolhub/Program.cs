using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using toolhub.Authorization;
using toolhub.Data;
using toolhub.Hubs;
using toolhub.Middleware;
using toolhub.Services;

var builder = WebApplication.CreateBuilder(args);

// 1. Connection Strings
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

// 2. Adding Services
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

// 2.1 Database & Identity Services
builder.Services.AddDatabaseDeveloperPageExceptionFilter();
builder.Services.AddDefaultIdentity<ApplicationUser>(options => options.SignIn.RequireConfirmedAccount = true)
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();

// 2.2 App Type Services
builder.Services.AddControllersWithViews();
builder.Services.AddSignalR();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddResponseCaching();
builder.Services.AddSession();

// 2.3 Authorization Policies & Handlers
builder.Services.AddSingleton<IAuthorizationHandler, ContributorAccessHandler>();
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("ContributorOwner", policy =>
        policy.Requirements.Add(new ContributorAccessRequirement(ContributorAccessLevel.Owner)));
    options.AddPolicy("ContributorEditor", policy =>
        policy.Requirements.Add(new ContributorAccessRequirement(ContributorAccessLevel.Owner, ContributorAccessLevel.Editor)));
    options.AddPolicy("ContributorResolver", policy =>
        policy.Requirements.Add(new ContributorAccessRequirement(ContributorAccessLevel.Owner, ContributorAccessLevel.Resolver)));
});

// 2.4 Dependency Injection
builder.Services.AddSingleton<CacheKeyHelper>();
builder.Services.AddScoped<IDbConnection>(_ => new SqlConnection(connectionString));
builder.Services.AddScoped<IWorkflowRepository, WorkflowRepository>();
builder.Services.AddScoped<IToolRepository, ToolRepository>();
builder.Services.AddScoped<IIssueRepository, IssueReposiory>();
builder.Services.AddScoped<IToolUpvoteRepository, ToolUpvoteRepostiory>();
builder.Services.AddScoped<IWorkflowUpvoteRepository, WorkflowUpvoteRepository>();
builder.Services.AddScoped<INotificationRepository, NotificationRepository>();
builder.Services.AddScoped<IContributorsRepository, ContributorsRepository>();

// 3. App building
var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.UseMiddleware<UrlLoggingMiddleware>();
app.UseMiddleware<RateLimitingMiddleware>();

app.UseResponseCaching();
app.UseAuthorization();
app.UseSession();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapHub<NotificationHub>("/notificationHub");

app.MapRazorPages()
   .WithStaticAssets();

app.Run();
