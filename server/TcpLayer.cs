using System.Net.Sockets;

namespace Telefon.Server;

class TCPConnectionHandler(int port, TimeSpan timeout, Action<TcpClient> handleClient)
{
    readonly TcpListener tcpListener = new(System.Net.IPAddress.Any, port);
    readonly Action<TcpClient> handleClient = handleClient;

    public void Start()
    {
        tcpListener.Start();
        Logger.LogInfo(LogCategory.Server, $"TCP Server started on port {port}");
        while (true)
        {
            var client = tcpListener.AcceptTcpClient();
            Logger.LogInfo(LogCategory.Connection, $"TCP Client connected: {client.Client.RemoteEndPoint}");
            
            var task = Task.Run(() => handleClient(client));
            TimeoutTask(task, timeout);
        }
    }

    private static async void TimeoutTask(Task task, TimeSpan timeout)
    {
        var cancellation = new CancellationTokenSource();

        if (await Task.WhenAny(task, Task.Delay(timeout, cancellation.Token)) == task)
        {
            cancellation.Cancel();
            return;
        }
        else
        {
            Logger.LogError(LogCategory.Disconnection, $"TCP Client timed out: {task.Id}");
        }
    }
}