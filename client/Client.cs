using System.Net.Sockets;
using Telefon.Shared;

namespace Telefon.Client;

/*
/// Top-up command
Start:
    TEST <phone>

Response:
    OK <transaction_id>
  or
    ERROR "reason"

Upload: (amount is {3000, 5000, 10000, 15000})
    COMMIT <transaction_id> <phone> <amount>

Response:
    OK
  or
    ERROR "reason"

/// History command
Start:
    HISTORY <phone>

Response:
    OK <transaction_id_1> <amount_1> <timestamp_1>
    ...
    END
*/

class Client
{
    private static readonly string[] numbers = [
        "06(20)1110001",
        "06(20)2220002",
        "06(30)3330003",
        "06(30)4440004",
        "06(70)5550005",
        "06(70)6660006",
        "06(50)7770007",
        "06(50)8880008",
        "06(40)1234567",
        "06(40)2345678"
    ];

    /*
        USAGE:
        dotnet run <correct|incorrect|timeout|mishandled|invalid_amount|history> <phone_number> <amount> [<server_address> <server_port>]
    */
    static void Main(string[] args)
    {
        if (args.Length < 1)
        {
            Console.WriteLine("Usage: dotnet run <correct|incorrect|timeout|mishandled|invalid_amount|stress_test> [<phone_number> <amount> <server_address> <server_port>]");
            return;
        }

        if (args[0] == "stress_test")
        {
            string stressAddress = args.Length >= 2 ? args[1] : "localhost";
            int stressPort;
            try {
                stressPort = args.Length >= 3 ? int.Parse(args[2]) : 1234;
            } catch (Exception) {
                Console.WriteLine("Invalid port. Must be an integer.");
                return;
            }

            StressTest(stressAddress, stressPort);
            return;
        }

        if (args[0] == "history")
        {
            if (args.Length < 2)
            {
                Console.WriteLine("Usage: dotnet run history <phone_number> [<server_address> <server_port>]");
                return;
            }

            string historyPhoneNumber = args[1];
            string historyAddress = args.Length >= 3 ? args[2] : "localhost";
            int historyPort;
            try {
                historyPort = args.Length >= 4 ? int.Parse(args[3]) : 1234;
            } catch (Exception) {
                Console.WriteLine("Invalid port. Must be an integer.");
                return;
            }

            using (TcpClient client = new(historyAddress, historyPort))
            {
                NetworkStream stream = client.GetStream();
                HistoryRequest(stream, historyPhoneNumber);
            }
            return;
        }

        if (args.Length < 3)
        {
            Console.WriteLine("Usage: dotnet run <correct|incorrect|timeout|mishandled|invalid_amount|history> <phone_number> <amount> [<server_address> <server_port>]");
            return;
        }

        string mode = args[0];
        string phoneNumber = args[1];
        int amount;
        try {
            amount = int.Parse(args[2]);
        } catch (Exception) {
            Console.WriteLine("Invalid amount. Must be an integer.");
            return;
        }
        string address = args.Length >= 4 ? args[3] : "localhost";
        int port;
        try {
            port = args.Length >= 5 ? int.Parse(args[4]) : 1234;
        } catch (Exception) {
            Console.WriteLine("Invalid port. Must be an integer.");
            return;
        }

        Action<NetworkStream, string, int> requestFunc = mode switch
        {
            "correct" => CorrectRequest,
            "incorrect" => IncorrectRequest,
            "timeout" => TimeoutRequest,
            "mishandled" => MishandledTransaction,
            "invalid_amount" => InvalidAmountRequest,
            _ => throw new ArgumentException("Invalid mode. Must be one of: correct, incorrect, timeout, mishandled, invalid_amount")
        };

        MakeRequest(requestFunc, phoneNumber, amount, address, port);
    }

    private static void MakeRequest(Action<NetworkStream, string, int> requestFunc, string phoneNumber, int amount, string address = "localhost", int port = 1234)
    {
        using (TcpClient client = new(address, port))
        {
            NetworkStream stream = client.GetStream();
            requestFunc(stream, phoneNumber, amount);
        }
    }

    private static void CorrectRequest(NetworkStream stream, string phoneNumber, int amount)
    {
        // Start
        stream.SendString(Log($"TEST {phoneNumber}"));
        string? response = stream.ReadString();
        if (response == null)
        {
            Console.WriteLine("Failed to read response from server, exiting.");
            return;
        }
        Console.WriteLine($"Received response: {response}");

        if (!response.StartsWith("OK"))
        {
            Console.WriteLine("Error from server, exiting.");
            return;
        }

        string transactionId = response.Split(' ')[1];

        // Upload
        stream.SendString(Log($"COMMIT {transactionId} {phoneNumber} {amount}"));
        response = stream.ReadString();
        Console.WriteLine($"Received response: {response}");
    }

    private static void IncorrectRequest(NetworkStream stream, string phoneNumber, int amount)
    {
        stream.SendString("INVALID REQUEST");
        string? response = stream.ReadString();
        if (response == null)
        {
            Console.WriteLine("Failed to read response from server, exiting.");
            return;
        }
        Console.WriteLine($"Received response: {response}");
    }

    private static void TimeoutRequest(NetworkStream stream, string phoneNumber, int amount)
    {
        stream.SendString(Log($"TEST {phoneNumber}"));
        string? response = stream.ReadString();
        if (response == null)
        {
            Console.WriteLine("Failed to read response from server, exiting.");
            return;
        }
        Console.WriteLine($"Received response: {response}");

        Thread.Sleep(TimeSpan.FromSeconds(20));
    }

    private static void MishandledTransaction(NetworkStream stream, string phoneNumber, int amount)
    {
        // Start
        stream.SendString(Log($"TEST {phoneNumber}"));
        string? response = stream.ReadString();
        if (response == null)
        {
            Console.WriteLine("Failed to read response from server, exiting.");
            return;
        }
        Console.WriteLine($"Received response: {response}");

        if (!response.StartsWith("OK"))
        {
            Console.WriteLine("Error from server, exiting.");
            return;
        }

        string transactionId = "INVALID_TRANSACTION_ID";
        
        // Upload
        stream.SendString(Log($"COMMIT {transactionId} {phoneNumber} {amount}"));
        response = stream.ReadString();
        Console.WriteLine($"Received response: {response}");
    }

    private static void InvalidAmountRequest(NetworkStream stream, string phoneNumber, int amount)
    {
        // Start
        stream.SendString(Log($"TEST {phoneNumber}"));
        string? response = stream.ReadString();
        if (response == null)
        {
            Console.WriteLine("Failed to read response from server, exiting.");
            return;
        }
        Console.WriteLine($"Received response: {response}");

        if (!response.StartsWith("OK"))
        {
            Console.WriteLine("Error from server, exiting.");
            return;
        }

        string transactionId = response.Split(' ')[1];
        
        // Upload
        stream.SendString(Log($"COMMIT {transactionId} {phoneNumber} 9999"));
        response = stream.ReadString();
        Console.WriteLine($"Received response: {response}");
    }

    private static void StressTest(string address = "localhost", int port = 1234)
    {
        Random rand = new();
        List<Task> tasks = [];
        for (int i = 0; i < 100; i++)
        {
            if (rand.NextDouble() < 0.1)
            {
                switch (rand.Next(4))
                {
                    case 0:
                        tasks.Add(Task.Run(() => MakeRequest(IncorrectRequest, numbers[rand.Next(numbers.Length)], 3000, address, port)));
                        break;
                    case 1:
                        tasks.Add(Task.Run(() => MakeRequest(TimeoutRequest, numbers[rand.Next(numbers.Length)], 3000, address, port)));
                        break;
                    case 2:
                        tasks.Add(Task.Run(() => MakeRequest(MishandledTransaction, numbers[rand.Next(numbers.Length)], 3000, address, port)));
                        break;
                    case 3:
                        tasks.Add(Task.Run(() => MakeRequest(InvalidAmountRequest, numbers[rand.Next(numbers.Length)], 3000, address, port)));
                        break;
                }
                continue;
            }

            string phoneNumber = numbers[rand.Next(numbers.Length)];
            int amount = new[] {3000, 5000, 10000, 15000}[rand.Next(4)];
            tasks.Add(Task.Run(() => MakeRequest(CorrectRequest, phoneNumber, amount, address, port)));
            Thread.Sleep(rand.Next(50, 200));
        }
        Task.WaitAll([.. tasks]);
    }

    private static void HistoryRequest(NetworkStream stream, string phoneNumber)
    {
        stream.ReadTimeout = (int)TimeSpan.FromSeconds(15).TotalMilliseconds;
        stream.WriteTimeout = (int)TimeSpan.FromSeconds(15).TotalMilliseconds;

        stream.SendString(Log($"HISTORY {phoneNumber}"));

        Console.WriteLine($"{"Transaction ID",-40} {"Amount",10} {"Timestamp"}");
        while (true)
        {
            string? response = stream.ReadString();
            if (response == null)
            {
                Console.WriteLine("Failed to read response from server, exiting.");
                break;
            }

            if (response == "END")
            {
                Console.WriteLine("End of history.");
                break;
            }    

            var parts = response.Split(' ');
            if (parts.Length < 2 || parts[0] != "OK")
            {
                Console.WriteLine($"Error from server: {response}");
                break;
            }

            Console.WriteLine($"{parts[1],-40} {parts[2],10} {parts[3]}");
        }
        
    }

    private static string Log(string message)
    {
        Console.WriteLine($"Sent to server: {message}");
        return message;
    }
}