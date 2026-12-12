# ToolHub

ToolHub is a web platform where students and developers can collect useful online tools, connect them into visual step-by-step workflows, and share them with others. It solves the problem of scattered bookmarks by organizing tools, workflows, upvotes, and issue tracking in one place.

---

## The Problem It Solves

As a student or developer, it is easy to end up with dozens of useful websites and tools saved across random browser bookmarks, notes, and chat messages. Even when you remember a tool, it is hard to remember how multiple tools fit together to finish a task, like going from design to deployment or from research to writing.

ToolHub solves this by giving everyone one central place to:
- Save and describe useful tools with direct links.
- Build visual node-based workflows that show how different tools connect in order.
- Keep workflows private for personal use or make them public for the community.
- Upvote helpful tools and workflows so the best ones stand out.
- Report and track issues on workflows, and receive real-time notifications when an admin verifies a tool or updates something.

---

## Tech Stack

| Layer | Technology |
| --- | --- |
| Framework | ASP.NET Core MVC (.NET 10) |
| Language | C# |
| ORM and Migrations | Entity Framework Core 10 (SQL Server) |
| Micro-ORM for Queries | Dapper |
| Authentication | ASP.NET Core Identity (with Role support) |
| Real-time Updates | SignalR (`NotificationHub`) |
| Frontend UI | Razor Views, Bootstrap, jQuery |
| Workflow Graph Editor | Drawflow |
| Database | Microsoft SQL Server |

---

## App Architecture

ToolHub follows a clean layered MVC architecture with the Repository Pattern. Controllers talk to repository interfaces instead of talking directly to the database. Entity Framework Core manages the database schema, migrations, and Identity tables, while Dapper powers fast SQL queries inside the repositories.

```mermaid
flowchart TB
    subgraph Client["Browser / Client"]
        Views["Razor Views & ViewComponents"]
        Drawflow["Drawflow Graph Editor"]
        SignalRClient["SignalR Client"]
    end

    subgraph Presentation["Presentation Layer"]
        Controllers["Controllers (Home, Tool, Workflow, Issue, Upvotes, Notification)"]
        AdminArea["Admin Area (DashboardController)"]
        Hub["SignalR Hub (NotificationHub)"]
    end

    subgraph Abstractions["Interfaces Layer"]
        IGeneric["IGenericRepository&lt;T&gt;"]
        RepoInterfaces["IToolRepository, IWorkflowRepository, IIssueRepository,<br/>INotificationRepository, IToolUpvoteRepository,<br/>IWorkflowUpvoteRepository, IContributerRepository"]
    end

    subgraph DataAccess["Repositories & Data Layer"]
        GenericRepo["GenericRepository&lt;T&gt; (Dapper)"]
        ConcreteRepos["ToolRepository, WorkflowRepository, IssueReposiory,<br/>NotificationRepository, ToolUpvoteRepostiory,<br/>WorkflowUpvoteRepository"]
        DbContext["ApplicationDbContext (EF Core + Identity)"]
    end

    DB[("SQL Server Database")]

    Views --> Controllers
    Views --> AdminArea
    Drawflow --> Controllers
    SignalRClient <--> Hub

    Controllers --> RepoInterfaces
    AdminArea --> RepoInterfaces
    AdminArea --> Hub

    IGeneric --> RepoInterfaces
    RepoInterfaces --> ConcreteRepos
    GenericRepo --> ConcreteRepos

    ConcreteRepos --> DB
    DbContext --> DB
```

---

## Interfaces and Repositories

All data access goes through a shared `IGenericRepository<T>` base contract, implemented by `GenericRepository<T>` using Dapper. Each feature extends it with its own interface and repository class.

```mermaid
classDiagram
    class IGenericRepository~T~ {
        +GetAllAsync()
        +GetByIdAsync(id)
        +AddAsync(entity)
        +UpdateAsync(entity)
        +DeleteAsync(id)
    }

    class GenericRepository~T~ {
        #IDbConnection _connection
        +GetAllAsync()
        +GetByIdAsync(id)
        +AddAsync(entity)
        +UpdateAsync(entity)
        +DeleteAsync(id)
    }

    IGenericRepository~T~ <|.. GenericRepository~T~
    IGenericRepository~T~ <|-- IToolRepository
    IGenericRepository~T~ <|-- IWorkflowRepository
    IGenericRepository~T~ <|-- IIssueRepository
    IGenericRepository~T~ <|-- INotificationRepository
    IGenericRepository~T~ <|-- IToolUpvoteRepository
    IGenericRepository~T~ <|-- IWorkflowUpvoteRepository
    IGenericRepository~T~ <|-- IContributerRepository

    IToolRepository <|.. ToolRepository
    IWorkflowRepository <|.. WorkflowRepository
    IIssueRepository <|.. IssueReposiory
    INotificationRepository <|.. NotificationRepository
    IToolUpvoteRepository <|.. ToolUpvoteRepostiory
    IWorkflowUpvoteRepository <|.. WorkflowUpvoteRepository
```

### Repository Breakdown

| Interface | Repository Class | Responsibility |
| --- | --- | --- |
| `IGenericRepository<T>` | `GenericRepository<T>` | Shared CRUD operations using Dapper and reflection |
| `IToolRepository` | `ToolRepository` | Tool search, user tools, total count, and removing tool links |
| `IWorkflowRepository` | `WorkflowRepository` | Creating and updating workflows with linked tools, public search, and contributor counts |
| `IIssueRepository` | `IssueReposiory` | Fetching issues by workflow or user and updating issue status |
| `INotificationRepository` | `NotificationRepository` | Loading user notifications, unread counts, and read/unread toggles |
| `IToolUpvoteRepository` | `ToolUpvoteRepostiory` | Checking user upvotes and counting given/received tool upvotes |
| `IWorkflowUpvoteRepository` | `WorkflowUpvoteRepository` | Checking user upvotes and counting given/received workflow upvotes |
| `IContributerRepository` | - | Defines workflow ownership transfer between contributors |

---

## Project Structure

```text
toolhub/
|-- Areas/
|   |-- Admin/                 # Admin dashboard for verifying tools and workflows
|   |-- Identity/              # ASP.NET Core Identity pages (login, register, account)
|-- Controllers/               # MVC controllers for Home, Tool, Workflow, Issue, Upvotes, Notifications
|-- Data/                      # EF Core DbContext, entity models, and migrations
|-- Hubs/                      # SignalR NotificationHub
|-- Interfaces/                # Repository interfaces
|-- Models/                    # ViewModels for views and components
|-- Repositories/              # Dapper-based repository implementations
|-- ViewComponents/            # Reusable UI components (ToolNodeViewComponent)
|-- Views/                     # Razor views and shared layouts
|-- wwwroot/                   # Static files, CSS, JS, Bootstrap, jQuery, and Drawflow
|-- Program.cs                 # App startup, DI registration, routing, and SignalR mapping
|-- toolhub.csproj             # Project file and NuGet dependencies
```

---

## Getting Started

1. Clone the repository and open the project folder.
2. Update the `DefaultConnection` string in `appsettings.json` to point to your SQL Server instance.
3. Apply the Entity Framework Core migrations to create the database:
   ```bash
   dotnet ef database update
   ```
4. Run the application:
   ```bash
   dotnet run
   ```
5. Open the local URL shown in the terminal to browse tools, build workflows, and test the app.
