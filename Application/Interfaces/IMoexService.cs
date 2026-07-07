using PriceMonitor.Application.Models;
using PriceMonitor.Domain.Enums;
using PriceMonitor.Domain.Models;

namespace PriceMonitor.Application.Interfaces;

public interface IMoexService : IDisposable
{
    Task<decimal?> FetchPriceAsync(PriceAlert alert);
    Task<MarketData?> FetchOneAsync(string ticker, InstrumentType type);
    Task<Dictionary<string, MarketData>> FetchBatchAsync(List<(string ticker, InstrumentType type)> items);
    Task<List<MarketInstrument>> LoadMarketAsync();
    void ClearCache();
}
