using System.Net.Sockets;

using Telefon.Shared;

/*
Kezdés:
    TEST <phone>

Válasz:
    OK <transaction_id>
  vagy
    ERROR "reason"

Feltöltés: (amount is {3000, 5000, 10000, 15000})
    COMMIT <transaction_id> <phone> <amount>

Válasz:
    OK
  vagy
    ERROR "reason"
*/

class Client
{
    static void Main(string[] args)
    {
        int port = 1234;
        string phoneNumber = "06(20)1110001";
        var tcpClient = new TcpClient();
        
        tcpClient.Connect("localhost", port);
        Console.WriteLine($"Connected to TCP server on port {port}");

        using (var stream = tcpClient.GetStream())
        {
            // Kezdés
            stream.SendString($"TEST {phoneNumber}");
            string response = stream.ReadString();
            Console.WriteLine($"Received response: {response}");

            if (!response.StartsWith("OK"))
            {
                Console.WriteLine("Error from server, exiting.");
                return;
            }

            string transactionId = response.Split(' ')[1];

            // Feltöltés
            string amount = "5000";
            stream.SendString($"COMMIT {transactionId} {phoneNumber} {amount}");
            response = stream.ReadString();
            Console.WriteLine($"Received response: {response}");
        }

        tcpClient.Close();
        Console.WriteLine("Disconnected from TCP server");
    }
}