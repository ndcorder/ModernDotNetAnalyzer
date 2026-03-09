namespace ModernDotNetAnalyzer;

public static class DiagnosticIds
{
    public const string AsyncDeadlock = "MDA001";
    public const string MutableRecord = "MDA002";
    public const string DateTimeNow = "MDA003";
    public const string CancellationTokenPropagation = "MDA004";
    public const string AsyncDisposableMisuse = "MDA005";
    public const string StringInterpolationInLogging = "MDA006";
}

public static class DiagnosticCategories
{
    public const string Reliability = "Reliability";
    public const string Design = "Design";
    public const string Usage = "Usage";
}
