using System;
using System.Linq;
using System.Threading;
using Database;
using Redage.SDK;

namespace NeptuneEvo.Database.Models
{
    public class Business
    {
        private static readonly nLog Log = new nLog("Database.Business");
                
        public static void Start()
        {
            var thread = new Thread(Worker);
            thread.IsBackground = true;
            thread.Name = "BusinessSave";
            thread.Start();
        }
        private static async void Worker()
        {
            while (true)
            {
                try
                {
                    // Сами бизнесы (владелец, продукты и т.п.) теперь пишет Persistence.PersistenceService (~3 сек).
                    // Здесь остаётся только история покупок.
                    if (Businesses.History.Repository.IsCountInsertHistory())
                    {
                        await using var db = new ServerBD("MainDB"); //В отдельном потоке

                        await Businesses.History.Repository.InsertHistory(db);
                    }
                }
                catch (Exception e)
                {
                    Debugs.Repository.Exception(e);
                }

                Thread.Sleep(1000 * 30);
            }
        }
    }
}