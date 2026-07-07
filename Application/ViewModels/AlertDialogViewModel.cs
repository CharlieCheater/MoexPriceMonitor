using PriceMonitor.Domain.Enums;
using PriceMonitor.Domain.Models;

namespace PriceMonitor.Application.ViewModels;

public class AlertDialogViewModel : ViewModelBase
{
    private string _ticker = "";
    private string _displayName = "";
    private int _typeIndex;
    private decimal _threshold;
    private int _comparisonIndex;
    private int _modeIndex;

    public string Ticker { get => _ticker; set => Set(ref _ticker, value); }
    public string DisplayName { get => _displayName; set => Set(ref _displayName, value); }
    public int TypeIndex { get => _typeIndex; set => Set(ref _typeIndex, value); }
    public decimal Threshold { get => _threshold; set => Set(ref _threshold, value); }
    public int ComparisonIndex { get => _comparisonIndex; set => Set(ref _comparisonIndex, value); }
    public int ModeIndex { get => _modeIndex; set => Set(ref _modeIndex, value); }

    public string[] TypeOptions { get; } = ["Акция", "Облигация"];
    public string[] ComparisonOptions { get; } = ["> (больше)", "< (меньше)"];
    public string[] ModeOptions { get; } = ["Одноразовое", "Постоянное"];

    public AlertDialogViewModel() { }

    public AlertDialogViewModel(PriceAlert existing)
    {
        _ticker = existing.Ticker;
        _displayName = existing.DisplayName;
        _typeIndex = existing.Type == InstrumentType.Stock ? 0 : 1;
        _threshold = existing.Threshold;
        _comparisonIndex = existing.Comparison == ComparisonMode.Greater ? 0 : 1;
        _modeIndex = existing.Mode == AlertMode.OneTime ? 0 : 1;
    }

    public PriceAlert BuildAlert()
    {
        return new PriceAlert
        {
            Ticker = Ticker.Trim().ToUpper(),
            DisplayName = string.IsNullOrWhiteSpace(DisplayName) ? Ticker.Trim().ToUpper() : DisplayName.Trim(),
            Type = TypeIndex == 0 ? InstrumentType.Stock : InstrumentType.Bond,
            Threshold = Threshold,
            Comparison = ComparisonIndex == 0 ? ComparisonMode.Greater : ComparisonMode.Less,
            Mode = ModeIndex == 0 ? AlertMode.OneTime : AlertMode.Recurring
        };
    }

    public void ApplyTo(PriceAlert alert)
    {
        alert.Ticker = Ticker.Trim().ToUpper();
        alert.DisplayName = string.IsNullOrWhiteSpace(DisplayName) ? Ticker.Trim().ToUpper() : DisplayName.Trim();
        alert.Type = TypeIndex == 0 ? InstrumentType.Stock : InstrumentType.Bond;
        alert.Threshold = Threshold;
        alert.Comparison = ComparisonIndex == 0 ? ComparisonMode.Greater : ComparisonMode.Less;
        alert.Mode = ModeIndex == 0 ? AlertMode.OneTime : AlertMode.Recurring;
    }
}
