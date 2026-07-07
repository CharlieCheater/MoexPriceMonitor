using PriceMonitor.Domain.Models;

namespace PriceMonitor.Application.Interfaces;

public interface IDataStore
{
    AppData Load();
    void Save(AppData data);
}
