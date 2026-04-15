using System.Net.Sockets;

namespace Telefon.Server;

class Server
{
    static void Main(string[] args)
    {
        if (args.Length == 0)
        {
            Console.WriteLine("Usage: dotnet run <users|topups|server> [<user_id>]");
            return;
        }

        switch (args[0])
        {
            case "users":
                Users();
                break;

            case "topups":
                if (args.Length == 1)
                {
                    Topups();
                }
                else
                {
                    if (int.TryParse(args[1], out int userId))
                    {
                        Topups(userId);
                    }
                    else
                    {
                        Console.WriteLine("Invalid user ID. Usage: dotnet run topups [<user_id>]");
                    }
                }
                break;

            case "server":
                Start();
                break;

            default:
                Console.WriteLine("Unknown command. Usage: dotnet run <users|topups|server>");
                break;
        }
    }

    private static void Start()
    {
        DatabaseManager dbManager = new("telefon.db", useDummyData: true);
        BusinessLogic businessLogic = new(dbManager);
        TCPConnectionHandler tcpHandler = new(1234, TimeSpan.FromSeconds(15), businessLogic.HandleTopUpRequest);

        tcpHandler.Start();
    }

    private static void Users()
    {
        Logger.LogInfo(LogCategory.Database, "Fetching users from database");

        DatabaseManager dbManager = new("telefon.db");
        var users = dbManager.GetUsers();
        foreach (var user in users)
        {
            Console.WriteLine($"ID: {user.Id}, Phone: {user.PhoneNumber}, Balance: {user.Balance}");
        }
    }

    private static void Topups()
    {
        Logger.LogInfo(LogCategory.Database, "Fetching topup records from database");

        DatabaseManager dbManager = new("telefon.db");
        var topups = dbManager.GetTopupRecords();
        foreach (var topup in topups)
        {
            Console.WriteLine($"ID: {topup.Id}, UserID: {topup.UserId}, TransactionID: {topup.TransactionId}, Amount: {topup.Amount}, Timestamp: {topup.Timestamp}");
        }
    }

    private static void Topups(int userId)
    {
        Logger.LogInfo(LogCategory.Database, $"Fetching topup records for user {userId} from database");

        DatabaseManager dbManager = new("telefon.db");
        try {
            var topups = dbManager.GetTopupRecordsForUser(userId);

            foreach (var topup in topups)
            {
                Console.WriteLine($"ID: {topup.Id}, UserID: {topup.UserId}, TransactionID: {topup.TransactionId}, Amount: {topup.Amount}, Timestamp: {topup.Timestamp}");
            }
        } catch (Exception) {
            Console.WriteLine($"User with ID {userId} not found.");
            return;
        }
    }
}