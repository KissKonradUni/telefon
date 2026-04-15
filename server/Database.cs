using Microsoft.Data.Sqlite;

namespace Telefon.Server;

public class User
{
    public required int Id { get; set; }
    public required string PhoneNumber { get; set; }
    public required string Balance { get; set; }
}

public class TopupRecord
{
    public required int Id { get; set; }
    public required int UserId { get; set; }
    public required string Amount { get; set; }
    public required DateTime Timestamp { get; set; }
}

// No reused database connection, let Ado.net handle it
class DatabaseManager
{
    private readonly string connectionString;

    public DatabaseManager(string filename, bool useDummyData = false)
    {
        connectionString = "Data Source=" + filename + ";Cache=Shared";
    
        if (RequiresMigration())
        {
            MigrateDatabase();
        }

        if (useDummyData)
        {
            foreach (var user in DummyData.Users)
            {
                AddUser(user);
            }
            Logger.LogInfo(LogCategory.Database, "Dummy data inserted into database");
        }


    }

    private bool RequiresMigration()
    {
        using var connection = new SqliteConnection(connectionString);
        connection.Open();

        var command = connection.CreateCommand();
        command.CommandText = "SELECT name FROM sqlite_master WHERE type='table' AND name='Users';";

        using var reader = command.ExecuteReader();
        return !reader.Read(); 
    }

    private void MigrateDatabase()
    {
        using var connection = new SqliteConnection(connectionString);
        connection.Open();

        var command = connection.CreateCommand();
        command.CommandText = @"
            PRAGMA foreign_keys = ON;
            PRAGMA journal_mode = WAL;

            CREATE TABLE IF NOT EXISTS Users (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                PhoneNumber TEXT NOT NULL UNIQUE,
                Balance TEXT NOT NULL
            );
            CREATE TABLE IF NOT EXISTS TopupRecords (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                UserId INTEGER NOT NULL,
                Amount TEXT NOT NULL,
                Timestamp TEXT NOT NULL,
                FOREIGN KEY(UserId) REFERENCES Users(Id)
            );
        ";
        command.ExecuteNonQuery();
        Logger.LogInfo(LogCategory.Database, "Database migration completed");
    }

    public void AddUser(User user)
    {
        using var connection = new SqliteConnection(connectionString);
        connection.Open();

        var command = connection.CreateCommand();
        command.CommandText = "INSERT INTO Users (PhoneNumber, Balance) VALUES (@phone, @balance);";
        command.Parameters.AddWithValue("@phone", user.PhoneNumber);
        command.Parameters.AddWithValue("@balance", user.Balance);
        command.ExecuteNonQuery();
    }

    public void AddTopupRecord(TopupRecord record)
    {
        using var connection = new SqliteConnection(connectionString);
        connection.Open();

        var command = connection.CreateCommand();
        command.CommandText = "INSERT INTO TopupRecords (UserId, Amount, Timestamp) VALUES (@userId, @amount, @timestamp);";
        command.Parameters.AddWithValue("@userId", record.UserId);
        command.Parameters.AddWithValue("@amount", record.Amount);
        command.Parameters.AddWithValue("@timestamp", record.Timestamp.ToString("o"));
        command.ExecuteNonQuery();
    }

    public IEnumerable<User> GetUsers()
    {
        using var connection = new SqliteConnection(connectionString);
        connection.Open();

        var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, PhoneNumber, Balance FROM Users;";

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            yield return new User
            {
                Id = reader.GetInt32(0),
                PhoneNumber = reader.GetString(1),
                Balance = reader.GetString(2)
            };
        }
    }

    public IEnumerable<TopupRecord> GetTopupRecords()
    {
        using var connection = new SqliteConnection(connectionString);
        connection.Open();

        var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, UserId, Amount, Timestamp FROM TopupRecords;";

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            yield return new TopupRecord
            {
                Id = reader.GetInt32(0),
                UserId = reader.GetInt32(1),
                Amount = reader.GetString(2),
                Timestamp = DateTime.Parse(reader.GetString(3))
            };
        }
    }
}