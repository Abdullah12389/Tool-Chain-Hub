using System.Data;
using Dapper;
using Microsoft.Data.Sqlite;

namespace toolhub.Tests;

public sealed class SqliteDbFixture : IDisposable
{
    public SqliteConnection Connection { get; }

    public SqliteDbFixture()
    {
        Connection = new SqliteConnection("Data Source=:memory:");
        Connection.Open();
        CreateSchema();
    }

    private void CreateSchema()
    {
        Connection.Execute("""
            CREATE TABLE AspNetUsers (
                Id TEXT PRIMARY KEY,
                UserName TEXT,
                Email TEXT,
                Bio TEXT,
                GithubProfileUrl TEXT
            );

            CREATE TABLE Tools (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL,
                Description TEXT NOT NULL,
                Url TEXT NOT NULL,
                UserId TEXT NOT NULL,
                IsVerified INTEGER NOT NULL DEFAULT 0,
                CreatedAt TEXT NOT NULL
            );

            CREATE TABLE Workflows (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Title TEXT NOT NULL,
                Description TEXT NOT NULL,
                IsVerified INTEGER NOT NULL DEFAULT 0,
                UserId TEXT NOT NULL,
                Visibility INTEGER NOT NULL DEFAULT 0,
                CreatedAt TEXT NOT NULL,
                GraphJson TEXT NOT NULL
            );

            CREATE TABLE ToolWorkflow (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                ToolId INTEGER NOT NULL,
                WorkflowId INTEGER NOT NULL
            );

            CREATE TABLE Issues (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Title TEXT NOT NULL,
                Desciption TEXT NOT NULL,
                UserId TEXT NOT NULL,
                WorkflowId INTEGER NOT NULL,
                Status INTEGER NOT NULL DEFAULT 0,
                CreatedAt TEXT NOT NULL,
                StartedAt TEXT NULL,
                ResolvedAt TEXT NULL
            );

            CREATE TABLE ToolUpvotes (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                UserId TEXT NOT NULL,
                ToolId INTEGER NOT NULL
            );

            CREATE TABLE WorkflowUpvotes (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                UserId TEXT NOT NULL,
                WorkflowId INTEGER NOT NULL
            );

            CREATE TABLE Notifications (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Content TEXT NOT NULL,
                UserId TEXT NOT NULL,
                IsRead INTEGER NOT NULL DEFAULT 0,
                CreatedAt TEXT NOT NULL
            );

            INSERT INTO AspNetUsers (Id, UserName, Email) VALUES ('user-1', 'alice', 'alice@example.com');
            INSERT INTO AspNetUsers (Id, UserName, Email) VALUES ('user-2', 'bob', 'bob@example.com');
        """);
    }

    public void Dispose()
    {
        Connection.Dispose();
    }
}
