using System.Net.Sockets;

namespace Telefon.Shared;

public static class NetworkStreamExtension
{
    public static string? ReadString(this NetworkStream stream)
    {
        try {
            List<byte> data = [];
            int b;
            while ((b = stream.ReadByte()) != -1)
            {
                if (b == ';') break; // End of message
                data.Add((byte)b);
            }
            string message = System.Text.Encoding.UTF8.GetString(data.ToArray());
            return message;
        } catch (Exception ex) {
            Console.WriteLine($"Error reading from TCP client: {ex.Message}");
            return null;
        }
    }

    public static void SendString(this NetworkStream stream, string message)
    {
        try {
            byte[] data = System.Text.Encoding.UTF8.GetBytes(message + ";");
            stream.Write(data, 0, data.Length);
        } catch (Exception ex) {
            Console.WriteLine($"Error writing to TCP client: {ex.Message}");
        }
    }
}