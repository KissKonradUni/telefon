using System.Net.Sockets;

namespace Telefon.Shared;

public static class NetworkStreamExtension
{
    public static string ReadString(this NetworkStream stream)
    {
        byte[] buffer = new byte[1024];
        int bytesRead = stream.Read(buffer, 0, buffer.Length);
        string message = System.Text.Encoding.UTF8.GetString(buffer, 0, bytesRead);
        //Logger.LogInfo(LogCategory.Receive, $"Received message from TCP client: {message}");

        return message;
    }

    public static void SendString(this NetworkStream stream, string message)
    {
        byte[] data = System.Text.Encoding.UTF8.GetBytes(message);
        stream.Write(data, 0, data.Length);
        //Logger.LogInfo(LogCategory.Send, $"Sent message to TCP client: {message}");
    }
}