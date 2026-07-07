using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Data;
using System.Windows.Input;
using PriceMonitor.Application.Interfaces;
using PriceMonitor.Domain.Enums;
using PriceMonitor.Domain.Models;

namespace PriceMonitor.Application.ViewModels;

public class MainViewModel : ViewModelBase
{
    private readonly IDataStore _dataStore;
    private readonly IMoexService _moex;
    private readonly IDialogService _dialogService;
    private readonly INotifyIconHost _notifyHost;
    private AppData _data = new();
    private List<MarketInstrument> _market = [];
    private System.Timers.Timer? _checkTimer;

    public ObservableCollection<PriceAlert> Alerts { get; } = [];

    public ListCollectionView MonitorView { get; private set; } = null!;

    private string _filterType = "Все";
    private string _filterStockType = "Все";
    private string _filterBondCategory = "Все";
    private string _filterTier = "Все";
    private string _searchText = "";

    public string FilterType { get => _filterType; set { if (Set(ref _filterType, value)) { OnPropertyChanged(nameof(IsStockTypeVisible)); OnPropertyChanged(nameof(IsBondCategoryVisible)); ApplyMonitorFilter(); } } }
    public string FilterStockType { get => _filterStockType; set { if (Set(ref _filterStockType, value)) ApplyMonitorFilter(); } }
    public string FilterBondCategory { get => _filterBondCategory; set { if (Set(ref _filterBondCategory, value)) ApplyMonitorFilter(); } }
    public string FilterTier { get => _filterTier; set { if (Set(ref _filterTier, value)) ApplyMonitorFilter(); } }
    public string SearchText { get => _searchText; set { if (Set(ref _searchText, value)) ApplyMonitorFilter(); } }

    public bool IsStockTypeVisible => FilterType is "Все" or "Акции";
    public bool IsBondCategoryVisible => FilterType is "Все" or "Облигации";

    public string[] TypeOptions { get; } = ["Все", "Акции", "Облигации"];
    public string[] StockTypeOptions { get; } = ["Все", "Обыкновенные", "Привилегированные"];
    public string[] BondCategoryOptions { get; } = ["Все", "ОФЗ", "Корпоративные"];
    public string[] TierOptions { get; } = ["Все", "1-2 эшелон", "3 эшелон"];

    private string _statusText = "Загрузка...";
    public string StatusText { get => _statusText; set => Set(ref _statusText, value); }

    private string _marketCountText = "";
    public string MarketCountText { get => _marketCountText; set => Set(ref _marketCountText, value); }

    private string _loadButtonText = "Загрузить рынок";
    public string LoadButtonText { get => _loadButtonText; set => Set(ref _loadButtonText, value); }

    private bool _loadButtonEnabled = true;
    public bool LoadButtonEnabled { get => _loadButtonEnabled; set => Set(ref _loadButtonEnabled, value); }

    private PriceAlert? _selectedAlert;
    public PriceAlert? SelectedAlert { get => _selectedAlert; set => Set(ref _selectedAlert, value); }

    public MainViewModel(IMoexService moex, IDataStore dataStore, INotifyIconHost notifyHost, IDialogService dialogService)
    {
        _moex = moex;
        _dataStore = dataStore;
        _notifyHost = notifyHost;
        _dialogService = dialogService;

        MonitorView = (ListCollectionView)CollectionViewSource.GetDefaultView(new List<MarketInstrument>());

        _data = _dataStore.Load();
        Alerts.Clear();
        foreach (var a in _data.Alerts) Alerts.Add(a);

        _ = Task.Run(async () =>
        {
            await Task.Delay(100);
            System.Windows.Application.Current.Dispatcher.Invoke(() =>
            {
                UpdateStatus();
                _ = RefreshAll();
                _ = LoadMarketAsync();
            });
        });
    }

    // ====== Commands ======

    public ICommand AddAlertCommand => new RelayCommand(_ => AddAlert());
    public ICommand EditAlertCommand => new RelayCommand(_ => EditAlert(), _ => SelectedAlert != null);
    public ICommand DeleteAlertCommand => new RelayCommand(_ => DeleteAlert(), _ => SelectedAlert != null);
    public ICommand ToggleAlertCommand => new RelayCommand(_ => ToggleAlert(), _ => SelectedAlert != null);
    public ICommand PinAlertCommand => new RelayCommand(_ => PinAlert(), _ => SelectedAlert != null);
    public ICommand SettingsCommand => new RelayCommand(_ => ShowSettings());
    public ICommand LoadMarketCommand => new RelayCommandAsync(async _ => await LoadMarketAsync(force: true));

    // ====== Alerts ======

    private void AddAlert()
    {
        var vm = new AlertDialogViewModel();
        if (_dialogService.ShowAlertDialog(vm))
        {
            var alert = vm.BuildAlert();
            _data.Alerts.Add(alert);
            Alerts.Add(alert);
            _dataStore.Save(_data);
        }
    }

    private void EditAlert()
    {
        if (SelectedAlert is not { } a) return;
        var vm = new AlertDialogViewModel(a);
        if (_dialogService.ShowAlertDialog(vm))
        {
            var idx = _data.Alerts.IndexOf(a);
            vm.ApplyTo(a);
            if (idx >= 0)
            {
                Alerts[idx] = a;
                _data.Alerts[idx] = a;
            }
            _dataStore.Save(_data);
        }
    }

    private void DeleteAlert()
    {
        if (SelectedAlert is not { } a) return;
        if (MessageBox.Show($"Удалить оповещение для {a.DisplayName}?", "", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        _data.Alerts.Remove(a);
        Alerts.Remove(a);
        _dataStore.Save(_data);
    }

    private void ToggleAlert()
    {
        if (SelectedAlert is not { } a) return;
        a.Active = !a.Active;
        _dataStore.Save(_data);
        var idx = Alerts.IndexOf(a);
        if (idx >= 0) { Alerts.RemoveAt(idx); Alerts.Insert(idx, a); }
    }

    private void PinAlert()
    {
        if (SelectedAlert is not { } a) return;
        a.Pinned = !a.Pinned;
        _dataStore.Save(_data);
        var idx = Alerts.IndexOf(a);
        if (idx >= 0) { Alerts.RemoveAt(idx); Alerts.Insert(idx, a); }
    }

    private void ShowSettings()
    {
        var vm = new SettingsDialogViewModel(_data.Settings);
        if (_dialogService.ShowSettingsDialog(vm))
        {
            _data.Settings = vm.BuildSettings();
            _dataStore.Save(_data);
            StartTimer();
            UpdateStatus();
        }
    }

    // ====== Monitor ======

    public async Task LoadMarketAsync(bool force = false)
    {
        try
        {
            if (force) _moex.ClearCache();
            LoadButtonText = "Загрузка...";
            LoadButtonEnabled = false;
            _market = await _moex.LoadMarketAsync();
            foreach (var m in _market)
                m.Pinned = _data.PinnedInstruments.Contains(m.SecId);

            MonitorView = (ListCollectionView)CollectionViewSource.GetDefaultView(_market);
            OnPropertyChanged(nameof(MonitorView));
            ApplyMonitorFilter();
            LoadButtonText = "Обновить рынок";
            LoadButtonEnabled = true;
        }
        catch
        {
            LoadButtonText = "Ошибка загрузки";
            LoadButtonEnabled = true;
        }
    }

    private void ApplyMonitorFilter()
    {
        MonitorView.Filter = obj =>
        {
            if (obj is not MarketInstrument m) return false;

            if (FilterType == "Акции" && m.AssetType != InstrumentType.Stock) return false;
            if (FilterType == "Облигации" && m.AssetType != InstrumentType.Bond) return false;

            if (FilterStockType == "Обыкновенные" && !(m.AssetType == InstrumentType.Stock && !m.IsPreferred)) return false;
            if (FilterStockType == "Привилегированные" && !(m.AssetType == InstrumentType.Stock && m.IsPreferred)) return false;

            if (FilterBondCategory == "ОФЗ" && !(m.AssetType == InstrumentType.Bond && m.IsOfz)) return false;
            if (FilterBondCategory == "Корпоративные" && !(m.AssetType == InstrumentType.Bond && !m.IsOfz)) return false;

            if (FilterTier == "1-2 эшелон" && !(m.ListLevel != null && m.ListLevel <= 2)) return false;
            if (FilterTier == "3 эшелон" && !(m.ListLevel == null || m.ListLevel >= 3)) return false;

            if (!string.IsNullOrWhiteSpace(SearchText))
            {
                var q = SearchText.Trim().ToUpper();
                if (!m.SecId.Contains(q) && !m.ShortName.ToUpper().Contains(q) && !m.Isin.Contains(q))
                    return false;
            }

            return true;
        };

        var count = MonitorView.OfType<object>().Count();
        MarketCountText = $"Показано: {count} / {_market.Count}";
    }

    // ====== Common ======

    private void UpdateStatus()
    {
        var active = _data.Alerts.Count(a => a.Active);
        StatusText = $"Оповещений: {_data.Alerts.Count} | Активно: {active} | Рынок: {_market.Count} | Интервал: {_data.Settings.CheckIntervalSeconds}с";
    }

    public void StartTimer()
    {
        _checkTimer?.Stop();
        _checkTimer?.Dispose();
        _checkTimer = new System.Timers.Timer(_data.Settings.CheckIntervalSeconds * 1000);
        _checkTimer.Elapsed += async (_, _) => await CheckAlerts();
        _checkTimer.Start();
    }

    public async Task CheckAlerts()
    {
        if (_data.Alerts.Count == 0) return;
        await RefreshAll();
        foreach (var alert in _data.Alerts.Where(a => a.Active && a.LastPrice != null))
        {
            var price = alert.LastPrice!.Value;
            bool crosses = alert.Comparison == ComparisonMode.Greater
                ? price >= alert.Threshold && alert.WasAboveThreshold != true
                : price <= alert.Threshold && alert.WasAboveThreshold != false;
            alert.WasAboveThreshold = price >= alert.Threshold;
            if (crosses) FireAlert(alert);
        }
    }

    private async Task RefreshAll()
    {
        var tickers = new List<(string, InstrumentType)>();
        foreach (var a in _data.Alerts) tickers.Add((a.Ticker, a.Type));
        var dict = await _moex.FetchBatchAsync(tickers);
        foreach (var a in _data.Alerts)
            if (dict.TryGetValue(a.Ticker, out var md))
                a.LastPrice = md.Price;
        _dataStore.Save(_data);
    }

    private void FireAlert(PriceAlert alert)
    {
        _notifyHost.ShowNotification($"🎯 {alert.DisplayName}", $"Цена {alert.LastPrice:F2} (порог {alert.Threshold:F2})\n{alert.Ticker} — {(alert.Comparison == ComparisonMode.Greater ? "выше" : "ниже")} порога");
        alert.LastTriggered = DateTime.Now;
        if (alert.Mode == AlertMode.OneTime) alert.Active = false;
    }

    public AppSettings? GetSettings() => _data?.Settings;

    public void Shutdown()
    {
        _checkTimer?.Stop();
        _checkTimer?.Dispose();
        _moex.Dispose();
    }
}
