using NeptuneEvo.Persistence;

namespace NeptuneEvo.Database.Models
{
    /// <summary>
    /// Раньше: собственный поток, flush раз в 30 сек, несинхронизированные коллекции.
    /// Теперь: обёртка над PersistenceService (flush ~3 сек одной транзакцией вместе с деньгами/банком).
    /// </summary>
    public class Items
    {
        public static void Start()
        {
            PersistenceService.Start();
        }

        public static bool IsItemUpdate(int sqlId) => PersistenceService.IsItemUpdatePending(sqlId);

        public static void AddItemUpdate(int sqlId, string locationName, int count, string data, string location, int slotId)
        {
            PersistenceService.MarkItemUpdate(sqlId, locationName, count, data, location, slotId);
        }

        public static void AddItemDelete(int sqlId)
        {
            PersistenceService.MarkItemDelete(sqlId);
        }
    }
}
