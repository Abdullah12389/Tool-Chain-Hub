using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.Web.CodeGenerators.Mvc.Templates.Blazor;

namespace toolhub.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Workflow> Workflows{get;set;}
    public DbSet<Tool> Tools{get;set;}
    public DbSet<Issue> Issues{get;set;}
    public DbSet<WorkflowUpvote> WorkflowUpvotes{get;set;}
    public DbSet<ToolUpvote> ToolUpvotes{get;set;}
    public DbSet<ToolWorkflow> ToolWorkflow{get;set;}
    public DbSet<Notification> Notifications{get;set;}
    public DbSet<Contributer> Contributers{get;set;}
    public DbSet<Contributors> Contributors{get;set;}
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.Entity<ToolWorkflow>()
            .HasOne(tw => tw.Workflow)
            .WithMany()
            .HasForeignKey(tw => tw.WorkflowId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ToolWorkflow>()
            .HasOne(tw => tw.Tool)
            .WithMany()
            .HasForeignKey(tw => tw.ToolId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ToolUpvote>()
            .HasOne(tu => tu.User)
            .WithMany()
            .HasForeignKey(tu => tu.UserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Contributer>()
            .HasOne(c => c.User)
            .WithMany()
            .HasForeignKey(c => c.UserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Contributors>()
            .HasOne(c => c.User)
            .WithMany()
            .HasForeignKey(c => c.UserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Contributors>()
            .HasOne(c => c.Workflow)
            .WithMany()
            .HasForeignKey(c => c.WorkflowId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<WorkflowUpvote>()
            .HasOne(wu => wu.User)
            .WithMany()
            .HasForeignKey(wu => wu.UserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Issue>()
            .HasOne(i => i.User)
            .WithMany()
            .HasForeignKey(i => i.UserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Notification>()
            .HasOne(n => n.User)
            .WithMany()
            .HasForeignKey(n => n.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
