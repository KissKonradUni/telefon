using System.Net.Sockets;

namespace Telefon.Server;

class Server
{
    static void Main(string[] args)
    {
        if (args.Length == 0)
        {
            Console.WriteLine("Usage: dotnet run <users|topups|server>");
            return;
        }

        switch (args[0])
        {
            case "users":
                Users();
                break;

            case "topups":
                Topups();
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
        TCPConnectionHandler tcpHandler = new(1234, (client) =>
        {
            NetworkStream stream = client.GetStream();
            string request = stream.ReadString();

            string response = $"Echo: {request}";
            stream.SendString(response);
        });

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
            Console.WriteLine($"ID: {topup.Id}, UserID: {topup.UserId}, Amount: {topup.Amount}, Timestamp: {topup.Timestamp}");
        }
    }
}