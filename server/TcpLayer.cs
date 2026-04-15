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
            
            var cancellation = new CancellationTokenSource();
            var task = Task.Run(() => handleClient(client, timeout), cancellation.Token);
            TimeoutTask(task, timeout, cancellation, client);
        }
    }

    private static async void TimeoutTask(Task task, TimeSpan timeout, CancellationTokenSource cancellation, TcpClient client)
    {
        if (await Task.WhenAny(task, Task.Delay(timeout, cancellation.Token)) == task)
        {
            cancellation.Cancel();
            client.Close();
            return;
        }
        else
        {
            Logger.LogError(LogCategory.Disconnection, $"TCP Client timed out: {task.Id}");
            client.Close();
        }
    }
}