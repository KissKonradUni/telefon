using System.Net.Sockets;
using Telefon.Shared;

namespace Telefon.Server;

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
*/

class BusinessLogic(DatabaseManager dbManager)
{
    private readonly DatabaseManager dbManager = dbManager;
    private static readonly string[] validAmounts = ["3000", "5000", "10000", "15000"];

    public void HandleRequest(TcpClient client, TimeSpan timeout)
    {
        NetworkStream stream = client.GetStream();
        stream.ReadTimeout = (int)timeout.TotalMilliseconds;
        stream.WriteTimeout = (int)timeout.TotalMilliseconds;
        string? request = stream.ReadString();
        if (request == null)
        {
            stream.SendString("ERROR \"Failed to read request.\"");
            return;
        }

        var parts = request.Split(' ');
        if (parts.Length == 0)
        {
            stream.SendString("ERROR \"Invalid request.\"");
            Logger.LogError(LogCategory.Business, $"Received empty request.");
            return;
        }

        switch (parts[0])
        {
            case "TEST":
                if (parts.Length != 2)
                {
                    stream.SendString("ERROR \"Invalid TEST request.\"");
                    Logger.LogError(LogCategory.Business, $"Received invalid TEST request: {request}");
                    return;
                }
                HandleTopUpRequest(stream, parts[1], timeout);
                break;

            case "HISTORY":
                if (parts.Length != 2)
                {
                    stream.SendString("ERROR \"Invalid HISTORY request.\"");
                    Logger.LogError(LogCategory.Business, $"Received invalid HISTORY request: {request}");
                    return;
                }
                HandleHistoryRequest(stream, parts[1]);
                break;

            default:
                stream.SendString("ERROR \"Unknown command.\"");
                Logger.LogError(LogCategory.Business, $"Received unknown command: {parts[0]}");
                break;
        }
    }

    private void HandleTopUpRequest(NetworkStream stream, string phoneNumber, TimeSpan timeout)
    {
        string phone = phoneNumber;
        int userId;
        try {
            var user = dbManager.GetUserByPhone(phone);
            userId = user.Id;
        } catch (Exception) {
            stream.SendString("ERROR \"User not found.\"");
            Logger.LogError(LogCategory.Business, $"User not found for phone: {phone}");
            return;
        }

        string transactionId = GenerateTransactionId();
        stream.SendString($"OK {transactionId}");

        // Feltöltés
        string? request = stream.ReadString();
        if (request == null)
        {
            stream.SendString("ERROR \"Failed to read request.\"");
            return;
        }
        var parts = request.Split(' ');
        if (parts.Length != 4 || parts[0] != "COMMIT")
        {
            stream.SendString("ERROR \"Invalid request.\"");
            Logger.LogError(LogCategory.Business, $"Received invalid request: {request}");
            return;
        }
        if (parts[1] != transactionId)
        {
            stream.SendString("ERROR \"Invalid transaction ID.\"");
            Logger.LogError(LogCategory.Business, $"Transaction ID mismatch: expected \"{transactionId}\", got \"{parts[1]}\"");
            Console.WriteLine($"Str length: {parts[1].Length}, expected length: {transactionId.Length}");
            return;
        }
        if (parts[2] != phone)
        {
            stream.SendString("ERROR \"Phone number mismatch.\"");
            Logger.LogError(LogCategory.Business, $"Phone number mismatch: expected {phone}, got {parts[2]}");
            return;
        }
        if (!validAmounts.Contains(parts[3]))
        {
            stream.SendString("ERROR \"Invalid amount.\"");
            Logger.LogError(LogCategory.Business, $"Invalid amount: {parts[3]}");
            return;
        }

        try {
            dbManager.TopUp(userId, int.Parse(parts[3]), transactionId);
            stream.SendString("OK");
        } catch (Exception ex) {
            stream.SendString($"ERROR \"Server error during topup.\"");
            Logger.LogError(LogCategory.Database, $"Error during topup: {ex.Message}");
        }

        Logger.LogInfo(LogCategory.Business, $"Processed topup for user {phone} with amount {parts[3]}");
    }

    private void HandleHistoryRequest(NetworkStream stream, string phoneNumber)
    {
        User user;
        try {
            user = dbManager.GetUserByPhone(phoneNumber);
        }
        catch (Exception) {
            stream.SendString("ERROR \"User not found.\"");
            Logger.LogError(LogCategory.Business, $"User not found for phone: {phoneNumber}");
            return;
        }

        var topups = dbManager.GetTopupRecordsForUser(user.Id);
        foreach (var topup in topups)        {
            stream.SendString($"OK {topup.TransactionId} {topup.Amount} {topup.Timestamp:o}");
        }
        stream.SendString("END");
    }

    private static string GenerateTransactionId()
    {
        return Guid.NewGuid().ToString();
    }
}