using NeptuneEvo.Persistence;

namespace NeptuneEvo.Database.Models
{
    /// <summary>
    /// Раньше: собственный поток с несинхронизированными Dictionary, flush раз в 1 сек, только для изменений >= 10 000.
    /// Теперь: тонкая обёртка над PersistenceService (единая транзакционная очередь, flush ~3 сек / по требованию).
    /// </summary>
    public class Money
    {
        public static void Start()
        {
            PersistenceService.Start();
        }

        public static void AddDonateUpdate(string login, int amount)
        {
            PersistenceService.MarkRedBucks(login, amount);
        }

        public static void AddMoneyUpdate(int uuid, long amount)
        {
            PersistenceService.MarkMoney(uuid, amount);
        }
    }
}
