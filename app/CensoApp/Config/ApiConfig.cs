namespace CensoApp.Config;

public static class ApiConfig
{
    public static string BaseUrl => DeviceInfo.DeviceType == DeviceType.Virtual
        ? "http://10.0.2.2:5000"
        : "http://127.0.0.1:5000";

    public static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(25);
}
