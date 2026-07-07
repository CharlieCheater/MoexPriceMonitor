namespace PriceMonitor.Application.Interfaces;

public interface INotifyIconHost
{
    void ShowNotification(string title, string text);
    void CloseApp();
}
