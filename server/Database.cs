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
    public required string TransactionId { get; set; }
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

            if (useDummyData)
            {
                foreach (var user in DummyData.Users)
                {
                    AddUser(user);
                }
                Logger.LogInfo(LogCategory.Database, "Dummy data inserted into database");
            }
        }
    }

    private bool RequiresMigration()
    {
        using var connection = new SqliteConnection(connectionString);
        connection.Open();

        try {
            var command = connection.CreateCommand();
            command.CommandText = "SELECT * FROM Users LIMIT 1;";
        
            using var reader = command.ExecuteReader();
            return !reader.Read(); 
        } catch (SqliteException) {
            return true; // Table doesn't exist, migration needed
        }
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
                TransactionId TEXT NOT NULL,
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

    public User GetUserByPhone(string phone)
    {
        using var connection = new SqliteConnection(connectionString);
        connection.Open();

        var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, PhoneNumber, Balance FROM Users WHERE PhoneNumber = @phone;";
        command.Parameters.AddWithValue("@phone", phone);

        using var reader = command.ExecuteReader();
        if (reader.Read())
        {
            return new User
            {
                Id = reader.GetInt32(0),
                PhoneNumber = reader.GetString(1),
                Balance = reader.GetString(2)
            };
        }
        else
        {
            throw new Exception("User not found");
        }
    }

    // Due to multithreading and transaction ACIDity, we will not use this, and instead create a new method where we:
    // - Start a transaction
    // - Read the user's current balance
    // - Update the user's balance with the new topup amount
    // - Insert a new topup record with the userId, amount and timestamp
    // - Commit the transaction
    // This locks the user's record for the duration of the transaction, preventing race conditions
    /*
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
    */

    public void TopUp(int userId, int amount, string transactionId)
    {
        using var connection = new SqliteConnection(connectionString);
        connection.Open();

        using var transaction = connection.BeginTransaction();
        
        // Read current balance
        var readCommand = connection.CreateCommand();
        readCommand.Transaction = transaction;
        readCommand.CommandText = "SELECT Balance FROM Users WHERE Id = @userId;";
        readCommand.Parameters.AddWithValue("@userId", userId);
        string currentBalance = (string?)readCommand.ExecuteScalar() ?? "0";

        // Update balance
        int newBalance = int.Parse(currentBalance) + amount;
        var updateCommand = connection.CreateCommand();
        updateCommand.Transaction = transaction;
        updateCommand.CommandText = "UPDATE Users SET Balance = @balance WHERE Id = @userId;";
        updateCommand.Parameters.AddWithValue("@balance", newBalance.ToString());
        updateCommand.Parameters.AddWithValue("@userId", userId);
        updateCommand.ExecuteNonQuery();

        // Insert topup record
        var insertCommand = connection.CreateCommand();
        insertCommand.Transaction = transaction;
        insertCommand.CommandText = "INSERT INTO TopupRecords (UserId, Amount, TransactionId, Timestamp) VALUES (@userId, @amount, @transactionId, @timestamp);";
        insertCommand.Parameters.AddWithValue("@userId", userId);
        insertCommand.Parameters.AddWithValue("@transactionId", transactionId);
        insertCommand.Parameters.AddWithValue("@amount", amount);
        insertCommand.Parameters.AddWithValue("@timestamp", DateTime.Now.ToString("o"));
        insertCommand.ExecuteNonQuery();

        transaction.Commit();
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
        command.CommandText = "SELECT Id, UserId, TransactionId, Amount, Timestamp FROM TopupRecords;";

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            yield return new TopupRecord
            {
                Id = reader.GetInt32(0),
                UserId = reader.GetInt32(1),
                TransactionId = reader.GetString(2),
                Amount = reader.GetString(3),
                Timestamp = DateTime.Parse(reader.GetString(4))
            };
        }
    }

    public IEnumerable<TopupRecord> GetTopupRecordsForUser(int userId)
    {
        using var connection = new SqliteConnection(connectionString);
        connection.Open();

        var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, UserId, TransactionId, Amount, Timestamp FROM TopupRecords WHERE UserId = @userId;";
        command.Parameters.AddWithValue("@userId", userId);

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            yield return new TopupRecord
            {
                Id = reader.GetInt32(0),
                UserId = reader.GetInt32(1),
                TransactionId = reader.GetString(2),
                Amount = reader.GetString(3),
                Timestamp = DateTime.Parse(reader.GetString(4))
            };
        }
    }
}