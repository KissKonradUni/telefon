using System.Net.Sockets;

namespace Telefon.Server;

class TCPConnectionHandler(int port, TimeSpan timeout, Action<TcpClient, TimeSpan> handleClient)
{
    readonly TcpListener tcpListener = new(System.Net.IPAddress.Any, port);
    readonly Action<TcpClient, TimeSpan> handleClient = handleClient;

    public void Start()
    {
        tcpListener.Start();
        Logger.LogInfo(LogCategory.Server, $"TCP Server started on port {port}");
        while (true)
        {
            var client = tcpListener.AcceptTcpClient();
            Logger.LogInfo(LogCategory.Connection, $"TCP Client connected: {client.Client.RemoteEndPoint}");
            RunClientSessionAsync(client, timeout, handleClient);
        }
    }

    private static async void RunClientSessionAsync(TcpClient client, TimeSpan timeout, Action<TcpClient, TimeSpan> handleClient)
    {
        var cancellation = new CancellationTokenSource();
        var handleTask = Task.Run(() => handleClient(client, timeout), cancellation.Token);

        await Task.WhenAny(handleTask, Task.Delay(timeout, cancellation.Token));

        if (!handleTask.IsCompleted) 
        {
            Logger.LogError(LogCategory.Disconnection, $"TCP Client timed out: {client.Client.RemoteEndPoint}");
            cancellation.Cancel();
            client.Close();
            return;
        }

        try {
            await handleTask;
        } catch (Exception ex) {
            Logger.LogError(LogCategory.Business, $"Error handling TCP client: {ex.Message}");
        }

        cancellation.Cancel();
        client.Close();
    }
}