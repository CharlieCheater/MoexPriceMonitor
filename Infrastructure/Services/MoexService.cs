using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using PriceMonitor.Application.Interfaces;
using PriceMonitor.Application.Models;
using PriceMonitor.Domain.Enums;
using PriceMonitor.Domain.Models;

namespace PriceMonitor.Infrastructure.Services;

public class MoexService : IMoexService
{
    private readonly HttpClient _http = new();
    private List<MarketInstrument>? _marketCache;

    public async Task<decimal?> FetchPriceAsync(PriceAlert alert)
    {
        var data = await FetchOneAsync(alert.Ticker, alert.Type);
        return data?.Price;
    }

    public async Task<MarketData?> FetchOneAsync(string ticker, InstrumentType type)
    {
        try
        {
            var url = type == InstrumentType.Stock
                ? $"http://iss.moex.com/iss/engines/stock/markets/shares/boards/TQBR/securities/{ticker}.json?iss.only=marketdata&iss.meta=off"
                : $"http://iss.moex.com/iss/engines/stock/markets/bonds/securities/{ticker}.json?iss.only=marketdata&iss.meta=off";

            var resp = await _http.GetAsync(url);
            resp.EnsureSuccessStatusCode();
            var json = await resp.Content.ReadFromJsonAsync<JsonElement>();
            if (!TryGetFirstRow(json, out var cols, out var row)) return null;
            var price = Cell(row, FindCol(cols, "LAST", "CURRENTVALUE", "PREVLEGALCLOSEPRICE"));
            var change = Cell(row, FindCol(cols, "CHANGE", "LASTCHANGEPRCNT", "CHANGETODAY"));
            var volume = Cell(row, FindCol(cols, "VOLTODAY", "VALUE"));
            return new MarketData(price, change, volume);
        }
        catch { return null; }
    }

    public async Task<Dictionary<string, MarketData>> FetchBatchAsync(List<(string ticker, InstrumentType type)> items)
    {
        var result = new Dictionary<string, MarketData>();
        var stocks = items.Where(x => x.type == InstrumentType.Stock).Select(x => x.ticker).Distinct().ToList();
        var bonds = items.Where(x => x.type == InstrumentType.Bond).Select(x => x.ticker).Distinct().ToList();
        if (stocks.Count > 0) await BatchFetchInto(result, stocks, true);
        if (bonds.Count > 0) await BatchFetchInto(result, bonds, false);
        return result;
    }

    private async Task BatchFetchInto(Dictionary<string, MarketData> target, List<string> tickers, bool isStocks)
    {
        var joined = string.Join(",", tickers);
        var url = isStocks
            ? $"http://iss.moex.com/iss/engines/stock/markets/shares/boards/TQBR/securities.json?securities={joined}&iss.only=marketdata&iss.meta=off"
            : $"http://iss.moex.com/iss/engines/stock/markets/bonds/securities.json?securities={joined}&iss.only=marketdata&iss.meta=off";
        try
        {
            var resp = await _http.GetAsync(url);
            resp.EnsureSuccessStatusCode();
            var json = await resp.Content.ReadFromJsonAsync<JsonElement>();
            if (!json.TryGetProperty("marketdata", out var md) || !md.TryGetProperty("columns", out var colsEl) || !md.TryGetProperty("data", out var dataEl)) return;
            var cols = colsEl.EnumerateArray().Select(c => c.GetString() ?? "").ToArray();
            var secIdx = FindCol(cols, "SECID");
            var priceIdx = FindCol(cols, "LAST", "CURRENTVALUE", "PREVLEGALCLOSEPRICE");
            var chgIdx = FindCol(cols, "CHANGE", "LASTCHANGEPRCNT", "CHANGETODAY");
            var volIdx = FindCol(cols, "VOLTODAY", "VALUE");
            foreach (var row in dataEl.EnumerateArray())
            {
                if (row.GetArrayLength() == 0) continue;
                var secid = secIdx >= 0 ? row[secIdx].GetString() : null;
                if (secid == null || !tickers.Contains(secid)) continue;
                target[secid] = new MarketData(Cell(row, priceIdx), Cell(row, chgIdx), Cell(row, volIdx));
            }
        }
        catch { }
    }

    public async Task<List<MarketInstrument>> LoadMarketAsync()
    {
        if (_marketCache != null) return _marketCache;

        var result = new List<MarketInstrument>();
        await LoadStocksAsync(result);
        await LoadBondsAsync(result);
        _marketCache = result;
        return result;
    }

    public void ClearCache() => _marketCache = null;

    private async Task LoadStocksAsync(List<MarketInstrument> target)
    {
        try
        {
            var url = "http://iss.moex.com/iss/engines/stock/markets/shares/boards/TQBR/securities.json?iss.meta=off&iss.only=securities,marketdata&securities.limit=0&marketdata.limit=0";
            var resp = await _http.GetAsync(url);
            resp.EnsureSuccessStatusCode();
            var json = await resp.Content.ReadFromJsonAsync<JsonElement>();

            var secCols = json.GetProperty("securities").GetProperty("columns").EnumerateArray().Select(c => c.GetString() ?? "").ToArray();
            var secData = json.GetProperty("securities").GetProperty("data");

            var mdCols = json.GetProperty("marketdata").GetProperty("columns").EnumerateArray().Select(c => c.GetString() ?? "").ToArray();
            var mdData = json.GetProperty("marketdata").GetProperty("data");

            var mdMap = new Dictionary<string, (JsonElement row, string[] cols)>();
            foreach (var row in mdData.EnumerateArray())
            {
                var secid = row[0].GetString();
                if (secid != null) mdMap[secid] = (row, mdCols);
            }

            foreach (var row in secData.EnumerateArray())
            {
                try
                {
                    var secid = RowStr(row, secCols, "SECID");
                    if (secid == null) continue;
                    var shortName = RowStr(row, secCols, "SHORTNAME") ?? secid;
                    var isin = RowStr(row, secCols, "ISIN") ?? "";
                    var typeName = RowStr(row, secCols, "TYPENAME") ?? "";
                    var listLevel = RowInt(row, secCols, "LISTLEVEL");

                    var isPref = typeName.Contains("привилегирован", StringComparison.OrdinalIgnoreCase);

                    var inst = new MarketInstrument
                    {
                        SecId = secid, ShortName = shortName, Isin = isin,
                        AssetType = InstrumentType.Stock, IsPreferred = isPref,
                        ListLevel = listLevel
                    };

                    if (mdMap.TryGetValue(secid, out var md))
                    {
                        var priceIdx = FindCol(md.cols, "LAST", "CURRENTVALUE");
                        var chgIdx = FindCol(md.cols, "CHANGE", "LASTCHANGEPRCNT");
                        var volIdx = FindCol(md.cols, "VOLTODAY", "VALUE");
                        inst.LastPrice = Cell(md.row, priceIdx);
                        inst.Change = Cell(md.row, chgIdx);
                        inst.Volume = Cell(md.row, volIdx);
                    }

                    target.Add(inst);
                }
                catch { }
            }
        }
        catch { }
    }

    private async Task LoadBondsAsync(List<MarketInstrument> target)
    {
        var seen = new HashSet<string>();
        await Task.WhenAll(
            LoadBondsFromBoardAsync(target, "TQOB", seen),
            LoadBondsFromBoardAsync(target, "TQOD", seen),
            LoadBondsFromBoardAsync(target, "TQCB", seen)
        );
    }

    private async Task LoadBondsFromBoardAsync(List<MarketInstrument> target, string board, HashSet<string> seen)
    {
        try
        {
            var url = $"http://iss.moex.com/iss/engines/stock/markets/bonds/boards/{board}/securities.json?iss.meta=off&iss.only=securities,marketdata&securities.limit=0&marketdata.limit=0";
            var resp = await _http.GetAsync(url);
            resp.EnsureSuccessStatusCode();
            var json = await resp.Content.ReadFromJsonAsync<JsonElement>();

            var secCols = json.GetProperty("securities").GetProperty("columns").EnumerateArray().Select(c => c.GetString() ?? "").ToArray();
            var secData = json.GetProperty("securities").GetProperty("data");

            var mdCols = json.GetProperty("marketdata").GetProperty("columns").EnumerateArray().Select(c => c.GetString() ?? "").ToArray();
            var mdData = json.GetProperty("marketdata").GetProperty("data");

            var mdMap = new Dictionary<string, (JsonElement row, string[] cols)>();
            foreach (var row in mdData.EnumerateArray())
            {
                var secid = row[0].GetString();
                if (secid != null) mdMap[secid] = (row, mdCols);
            }

            foreach (var row in secData.EnumerateArray())
            {
                try
                {
                    var secid = RowStr(row, secCols, "SECID");
                    if (secid == null) continue;
                    lock (seen) { if (!seen.Add(secid)) continue; }

                    var shortName = RowStr(row, secCols, "SHORTNAME") ?? secid;
                    var isin = RowStr(row, secCols, "ISIN") ?? "";
                    var secType = RowStr(row, secCols, "SECTYPE") ?? "";
                    var typeName = RowStr(row, secCols, "TYPENAME") ?? "";
                    var listLevel = RowInt(row, secCols, "LISTLEVEL");

                    bool isOfz = secType.Contains("ofz", StringComparison.OrdinalIgnoreCase)
                        || typeName.Contains("федеральн", StringComparison.OrdinalIgnoreCase)
                        || shortName.StartsWith("ОФЗ", StringComparison.OrdinalIgnoreCase);

                    var inst = new MarketInstrument
                    {
                        SecId = secid, ShortName = shortName, Isin = isin,
                        AssetType = InstrumentType.Bond, IsOfz = isOfz,
                        ListLevel = listLevel
                    };

                    if (mdMap.TryGetValue(secid, out var md))
                    {
                        var priceIdx = FindCol(md.cols, "LAST", "CURRENTVALUE", "PREVLEGALCLOSEPRICE");
                        var chgIdx = FindCol(md.cols, "CHANGE", "LASTCHANGEPRCNT", "CHANGETODAY");
                        var volIdx = FindCol(md.cols, "VOLTODAY", "VALUE");
                        var yieldIdx = FindCol(md.cols, "YIELD");
                        inst.LastPrice = Cell(md.row, priceIdx);
                        inst.Change = Cell(md.row, chgIdx);
                        inst.Volume = Cell(md.row, volIdx);
                        inst.Yield = Cell(md.row, yieldIdx);
                    }

                    lock (seen) { target.Add(inst); }
                }
                catch { }
            }
        }
        catch { }
    }

    private static bool TryGetFirstRow(JsonElement json, out string[] cols, out JsonElement row)
    {
        cols = []; row = default;
        if (!json.TryGetProperty("marketdata", out var md) || !md.TryGetProperty("columns", out var colsEl) || !md.TryGetProperty("data", out var dataEl)) return false;
        cols = colsEl.EnumerateArray().Select(c => c.GetString() ?? "").ToArray();
        if (dataEl.GetArrayLength() == 0) return false;
        row = dataEl[0]; return true;
    }

    private static int FindCol(string[] cols, params string[] names)
    {
        foreach (var name in names)
        {
            var idx = Array.IndexOf(cols, name);
            if (idx >= 0) return idx;
        }
        return -1;
    }

    private static decimal? Cell(JsonElement row, int idx)
    {
        if (idx < 0 || idx >= row.GetArrayLength()) return null;
        var val = row[idx];
        return val.ValueKind == JsonValueKind.Null ? null : val.GetDecimal();
    }

    private static string? RowStr(JsonElement row, string[] cols, string name)
    {
        var idx = Array.IndexOf(cols, name);
        if (idx < 0 || idx >= row.GetArrayLength()) return null;
        var val = row[idx];
        return val.ValueKind == JsonValueKind.Null ? null : val.GetString();
    }

    private static int? RowInt(JsonElement row, string[] cols, string name)
    {
        var idx = Array.IndexOf(cols, name);
        if (idx < 0 || idx >= row.GetArrayLength()) return null;
        var val = row[idx];
        return val.ValueKind == JsonValueKind.Null ? null : val.GetInt32();
    }

    public void Dispose() => _http.Dispose();
}
