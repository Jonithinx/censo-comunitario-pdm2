namespace CensoApp.Config;

public static class ApiConfig
{
    public const string BaseUrl = "http://127.0.0.1:5000";
    public static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(25);
}

