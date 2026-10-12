namespace NeptuneEvo.Database.Models
{
    public class Repository
    {
        public static void InitSave()
        {
            Houses.Start();
            Business.Start();
            Bank.Start();
            GameLog.Start();
            Phone.Start();
            // Деньги, банк, RedBucks, предметы, владельцы домов/гаражей/бизнесов/авто - единый write-behind с транзакцией
            Persistence.PersistenceService.Start();
            Members.Start();
        }
    }
}