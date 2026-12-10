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
}
