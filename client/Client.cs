using System.Net.Sockets;

class Client
{
    static void Main(string[] args)
    {
        int port = 1234;
        var tcpClient = new TcpClient();
        
        tcpClient.Connect("localhost", port);
        Console.WriteLine($"Connected to TCP server on port {port}");

        using (var stream = tcpClient.GetStream())
        {
            string message = "Hello, TCP Server!";
            byte[] data = System.Text.Encoding.UTF8.GetBytes(message);
            stream.Write(data, 0, data.Length);
            Console.WriteLine($"Sent message to TCP server: {message}");

            byte[] buffer = new byte[1024];
            int bytesRead = stream.Read(buffer, 0, buffer.Length);
            string response = System.Text.Encoding.UTF8.GetString(buffer, 0, bytesRead);
            Console.WriteLine($"Received response from TCP server: {response}");
        }

        tcpClient.Close();
        Console.WriteLine("Disconnected from TCP server");
    }
}