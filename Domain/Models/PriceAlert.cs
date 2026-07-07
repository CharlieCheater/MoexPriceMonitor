using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using PriceMonitor.Domain.Enums;

namespace PriceMonitor.Domain.Models;

public class PriceAlert : INotifyPropertyChanged
{
    private decimal? _lastPrice;
    private DateTime? _lastTriggered;
    private bool _active = true;
    private bool _pinned;

    public Guid Id { get; set; } = Guid.NewGuid();
    public string Ticker { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public InstrumentType Type { get; set; }
    public decimal Threshold { get; set; }
    public ComparisonMode Comparison { get; set; }
    public AlertMode Mode { get; set; }
    public bool Active { get => _active; set => Set(ref _active, value); }
    public bool Pinned { get => _pinned; set => Set(ref _pinned, value); }
    public decimal? LastPrice { get => _lastPrice; set => Set(ref _lastPrice, value); }
    public DateTime? LastTriggered { get => _lastTriggered; set => Set(ref _lastTriggered, value); }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public bool? WasAboveThreshold { get; set; }

    [JsonIgnore] public string DisplayType => Type == InstrumentType.Stock ? "Акция" : "Облигация";
    [JsonIgnore] public string DisplayComparison => Comparison == ComparisonMode.Greater ? ">" : "<";
    [JsonIgnore] public string DisplayMode => Mode == AlertMode.OneTime ? "Однораз." : "Постоян.";
    [JsonIgnore] public string DisplayLastPrice => LastPrice?.ToString("F2") ?? "—";
    [JsonIgnore] public string DisplayLastTriggered => LastTriggered?.ToString("dd.MM HH:mm") ?? "—";
    [JsonIgnore] public string DisplayActive => Active ? "Да" : "Нет";
    [JsonIgnore] public string DisplayPinned => Pinned ? "📌" : "";

    public event PropertyChangedEventHandler? PropertyChanged;

    private void Set<T>(ref T field, T value, [CallerMemberName] string name = "")
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
