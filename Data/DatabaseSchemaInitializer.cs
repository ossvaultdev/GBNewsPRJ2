using Microsoft.EntityFrameworkCore;

namespace GBNews_PRJ1.Data;

public static class DatabaseSchemaInitializer
{
    private static readonly string[] UserProfileColumns =
    [
        "FirstName",
        "LastName",
        "Street",
        "HouseNumber",
        "City",
        "Country"
    ];

    public static async Task EnsureUserProfileColumnsAsync(ApplicationDbContext dbContext)
    {
        await dbContext.Database.OpenConnectionAsync();
        try
        {
            var connection = dbContext.Database.GetDbConnection();
            var existingColumns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            await using (var command = connection.CreateCommand())
            {
                command.CommandText = "PRAGMA table_info('AspNetUsers');";
                await using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    existingColumns.Add(reader.GetString(1));
                }
            }

            foreach (var column in UserProfileColumns)
            {
                if (existingColumns.Contains(column))
                {
                    continue;
                }

                await using var command = connection.CreateCommand();
                command.CommandText =
                    $"ALTER TABLE \"AspNetUsers\" ADD COLUMN \"{column}\" TEXT NOT NULL DEFAULT '';";
                await command.ExecuteNonQueryAsync();
            }
        }
        finally
        {
            await dbContext.Database.CloseConnectionAsync();
        }
    }

    public static async Task EnsureDprmTablesAsync(ApplicationDbContext dbContext)
    {
        await dbContext.Database.OpenConnectionAsync();
        try
        {
            var connection = dbContext.Database.GetDbConnection();
            await using var command = connection.CreateCommand();
            command.CommandText = """
                CREATE TABLE IF NOT EXISTS "DprmWorkspaces" (
                    "Id" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                    "Name" TEXT NOT NULL,
                    "UserId" TEXT NOT NULL,
                    "AcquisitionCompleted" INTEGER NOT NULL DEFAULT 0,
                    "TransformationCompleted" INTEGER NOT NULL DEFAULT 0,
                    "CreatedAt" TEXT NOT NULL
                );
                CREATE TABLE IF NOT EXISTS "DprmApiRequests" (
                    "Id" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                    "Name" TEXT NOT NULL,
                    "Url" TEXT NOT NULL,
                    "Method" TEXT NOT NULL DEFAULT 'GET',
                    "Headers" TEXT NOT NULL DEFAULT '',
                    "Query" TEXT NOT NULL DEFAULT '',
                    "Description" TEXT NOT NULL DEFAULT '',
                    "ValidKey" TEXT NOT NULL DEFAULT '',
                    "StartKey" TEXT NOT NULL DEFAULT '',
                    "EndKey" TEXT NOT NULL DEFAULT '',
                    "WorkspaceId" INTEGER NOT NULL,
                    FOREIGN KEY ("WorkspaceId") REFERENCES "DprmWorkspaces" ("Id") ON DELETE CASCADE
                );
                CREATE TABLE IF NOT EXISTS "DprmAcquisitionResults" (
                    "Id" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                    "WorkspaceId" INTEGER NOT NULL,
                    "RequestId" INTEGER NOT NULL,
                    "RequestName" TEXT NOT NULL,
                    "StatusCode" INTEGER NOT NULL,
                    "Content" TEXT NOT NULL DEFAULT '{}',
                    "TransformedContent" TEXT NOT NULL DEFAULT '{}',
                    "ExecutedAt" TEXT NOT NULL,
                    FOREIGN KEY ("WorkspaceId") REFERENCES "DprmWorkspaces" ("Id") ON DELETE CASCADE
                );
                CREATE TABLE IF NOT EXISTS "DprmTransformationDataSets" (
                    "Id" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                    "Name" TEXT NOT NULL,
                    "Content" TEXT NOT NULL DEFAULT '{}',
                    "SourceResultIds" TEXT NOT NULL DEFAULT '',
                    "WorkspaceId" INTEGER NOT NULL,
                    "CreatedAt" TEXT NOT NULL,
                    FOREIGN KEY ("WorkspaceId") REFERENCES "DprmWorkspaces" ("Id") ON DELETE CASCADE
                );
                """;
            await command.ExecuteNonQueryAsync();
        }
        finally
        {
            await dbContext.Database.CloseConnectionAsync();
        }
    }
}
