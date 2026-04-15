namespace Telefon.Server;

enum LogLevel
{
    Info,
    Warning,
    Error
}

enum LogCategory
{
    Server,
    Connection,
    Disconnection,
    Business,
    Database,
    Error
}

class Logger
{
    public static void Log(LogLevel level, LogCategory category, string message)
    {
        string timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        string color = level switch
        {
            LogLevel.Info => "\u001b[32m",    // Green
            LogLevel.Warning => "\u001b[33m", // Yellow
            LogLevel.Error => "\u001b[31m",   // Red
            _ => "\u001b[37m"                 // White
        };
        Console.WriteLine($"[{timestamp}] [{level}] [{category}] {color}{message}\u001b[0m");
    }

    public static void LogInfo(LogCategory category, string message)
    {
        Log(LogLevel.Info, category, message);
    }

    public static void LogWarning(LogCategory category, string message)
    {
        Log(LogLevel.Warning, category, message);
    }

    public static void LogError(LogCategory database, string v)
    {
        Log(LogLevel.Error, database, v);
    }
}