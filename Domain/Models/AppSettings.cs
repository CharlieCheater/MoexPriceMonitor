namespace PriceMonitor.Domain.Models;

public class AppSettings
{
    public int CheckIntervalSeconds { get; set; } = 60;
    public bool MinimizeToTray { get; set; } = true;
}
