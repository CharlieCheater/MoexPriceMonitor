namespace PriceMonitor.Domain.Models;

public class AppData
{
    public AppSettings Settings { get; set; } = new();
    public List<PriceAlert> Alerts { get; set; } = [];
    public HashSet<string> PinnedInstruments { get; set; } = [];
}
