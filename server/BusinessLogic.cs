using System.Net.Sockets;
using Telefon.Shared;

namespace Telefon.Server;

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

class BusinessLogic(DatabaseManager dbManager)
{
    private readonly DatabaseManager dbManager = dbManager;
    private static readonly string[] validAmounts = ["3000", "5000", "10000", "15000"];

    public void HandleTopUpRequest(TcpClient client, TimeSpan timeout)
    {
        NetworkStream stream = client.GetStream();
        stream.ReadTimeout = (int)timeout.TotalMilliseconds;
        stream.WriteTimeout = (int)timeout.TotalMilliseconds;
        string request = stream.ReadString();

        // Kezdés
        string[] parts = request.Split(' ');
        if (parts.Length != 2 || parts[0] != "TEST")
        {
            stream.SendString("ERROR \"Invalid request.\"");
            Logger.LogError(LogCategory.Business, $"Received invalid request: {request}");
            return;
        }

        string phone = parts[1];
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
        request = stream.ReadString();
        parts = request.Split(' ');
        if (parts.Length != 4 || parts[0] != "COMMIT")
        {
            stream.SendString("ERROR \"Invalid request.\"");
            Logger.LogError(LogCategory.Business, $"Received invalid request: {request}");
            return;
        }
        if (parts[1] != transactionId)
        {
            stream.SendString("ERROR \"Invalid transaction ID.\"");
            Logger.LogError(LogCategory.Business, $"Transaction ID mismatch: expected {transactionId}, got {parts[1]}");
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

    private static string GenerateTransactionId()
    {
        return Guid.NewGuid().ToString();
    }
}