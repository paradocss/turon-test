using System;
using System.Linq;
using System.Threading;
using Database;
using NeptuneEvo.Houses;
using Redage.SDK;

namespace NeptuneEvo.Database.Models
{
    public class Houses
    {
        /***
         * Дома
         * Гаражи
         * Фурнитура
         */
        private static readonly nLog Log = new nLog("Database.Houses");
                
        public static void Start()
        {
            var thread = new Thread(Worker);
            thread.IsBackground = true;
            thread.Name = "HousesSave";
            thread.Start();
        }
        private static async void Worker()
        {
            while (true)
            {
                try
                {
                    // Дома и гаражи (владелец и т.п.) теперь пишет Persistence.PersistenceService (~3 сек, в общей транзакции).
                    // Здесь остаётся только мебель.
                    var houseFurnitures = HouseManager.Houses
                        .ToList()
                        .Where(h => h != null && h.IsFurnitureSave)
                        .ToList();
                    
                    if (houseFurnitures.Count > 0)
                    {
                        await using var db = new ServerBD("MainDB");//В отдельном потоке 

                        foreach (var house in houseFurnitures)
                        {
                            house.IsFurnitureSave = false;
                            
                            await FurnitureManager.Save(db, house.ID);
                        }
                    }
                }
                catch (Exception e)
                {
                    Log.Write($"LogsWorker Exception: {e.ToString()}");
                }
                Thread.Sleep(1000 * 30);
            }
        }
    }
}