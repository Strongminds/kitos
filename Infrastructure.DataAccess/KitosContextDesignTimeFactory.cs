using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;

namespace Infrastructure.DataAccess
{
    /// <summary>
    /// Used by 'dotnet ef' tooling at design time (migrations, scaffolding).
    /// Reads the connection string from <c>ConnectionStrings__KitosContext</c>,
    /// falling back to <c>Presentation.Web/appsettings.json</c>.
    /// </summary>
    public class KitosContextDesignTimeFactory : IDesignTimeDbContextFactory<KitosContext>
    {
        private const string ConnectionStringName = "KitosContext";
        private const string EnvVar = "ConnectionStrings__" + ConnectionStringName;
        private const string AppSettingsPath = "Presentation.Web/appsettings.json";

        public KitosContext CreateDbContext(string[] args)
        {
            var connectionString = ResolveConnectionString();
            var pgCsb = new NpgsqlConnectionStringBuilder(connectionString) { SearchPath = "dbo,public" };
            var optionsBuilder = new DbContextOptionsBuilder<KitosContext>();
            optionsBuilder
                .UseLazyLoadingProxies()
                .UseNpgsql(pgCsb.ConnectionString,
                    npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory", "dbo"))
                .ReplaceService<IMigrationsSqlGenerator, KitosNpgsqlMigrationsSqlGenerator>();

            return new KitosContext(optionsBuilder.Options);
        }

        private static string ResolveConnectionString()
        {
            var connectionString = Environment.GetEnvironmentVariable(EnvVar);
            if (!string.IsNullOrWhiteSpace(connectionString))
                return connectionString;

            connectionString = ReadAppSettingsConnectionString();
            if (!string.IsNullOrWhiteSpace(connectionString))
                return connectionString;

            throw new InvalidOperationException(
                $"Design-time DB context requires '{EnvVar}' or 'ConnectionStrings:{ConnectionStringName}' in '{AppSettingsPath}'.");
        }

        private static string? ReadAppSettingsConnectionString()
        {
            var appSettingsPath = FindAppSettings();
            if (appSettingsPath is null)
                return null;

            using var appSettings = File.OpenRead(appSettingsPath);
            var configuration = JsonNode.Parse(appSettings,
                new JsonNodeOptions { PropertyNameCaseInsensitive = true },
                new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
            return configuration?["ConnectionStrings"]?[ConnectionStringName]?.GetValue<string>();
        }

        private static string? FindAppSettings()
        {
            // EF tools can start in either the solution directory or a project directory.
            for (var directory = new DirectoryInfo(Directory.GetCurrentDirectory()); directory is not null; directory = directory.Parent)
            {
                var path = Path.Combine(directory.FullName, AppSettingsPath);
                if (File.Exists(path))
                    return path;
            }

            return null;
        }
    }
}
