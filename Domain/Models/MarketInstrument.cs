using System.Text.Json.Serialization;
using PriceMonitor.Domain.Enums;

namespace PriceMonitor.Domain.Models;

public class MarketInstrument
{
    public string SecId { get; set; } = "";
    public string ShortName { get; set; } = "";
    public string Isin { get; set; } = "";
    public InstrumentType AssetType { get; set; }

    [JsonIgnore] public bool IsPreferred { get; set; }
    [JsonIgnore] public int? ListLevel { get; set; }
    [JsonIgnore] public bool IsOfz { get; set; }

    [JsonIgnore] public bool Pinned { get; set; }

    [JsonIgnore] public decimal? LastPrice { get; set; }
    [JsonIgnore] public decimal? Change { get; set; }
    [JsonIgnore] public decimal? Volume { get; set; }
    [JsonIgnore] public decimal? Yield { get; set; }

    [JsonIgnore] public string DisplayType => AssetType == InstrumentType.Stock ? "Акция" : "Облигация";
    [JsonIgnore] public string DisplayStockType => AssetType == InstrumentType.Stock ? (IsPreferred ? "Прив" : "Обыкн") : "—";
    [JsonIgnore] public string DisplayBondCategory => AssetType == InstrumentType.Bond ? (IsOfz ? "ОФЗ" : "Корпор.") : "—";
    [JsonIgnore] public string DisplayListLevel => ListLevel != null ? (ListLevel <= 2 ? "1-2 эш." : "3 эш.") : "";
    [JsonIgnore] public string DisplayPrice => LastPrice?.ToString("F2") ?? "—";
    [JsonIgnore] public string DisplayChange => Change != null ? (Change >= 0 ? "+" : "") + Change.Value.ToString("F2") + "%" : "—";
    [JsonIgnore] public string DisplayVolume => Volume != null ? Volume.Value.ToString("N0") : "—";
    [JsonIgnore] public string DisplayYield => Yield != null ? Yield.Value.ToString("F2") + "%" : "—";
    [JsonIgnore] public string DisplayPinned => Pinned ? "📌" : "";
}
