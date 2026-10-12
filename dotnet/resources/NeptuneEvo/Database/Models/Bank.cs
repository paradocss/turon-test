using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Database;
using LinqToDB;
using Redage.SDK;

namespace NeptuneEvo.Database.Models
{
    public class Bank
    {
        private static readonly nLog Log = new nLog("Database.GameLog");
                
        public static void Start()
        {
            var thread = new Thread(Worker);
            thread.IsBackground = true;
            thread.Name = "BankSave";
            thread.Start();
        }
        private static async void Worker()
        {
            while (true)
            {
                try
                {
                    // Балансы счетов теперь пишет Persistence.PersistenceService (~3 сек, одной транзакцией).
                    // Здесь остаётся только удаление счетов.
                    List<int> dellList;
                    lock (DellList)
                    {
                        dellList = DellList.ToList();
                        DellList.Clear();
                    }

                    if (dellList.Count > 0)
                    {
                        await using var db = new ServerBD("MainDB");//В отдельном потоке 

                        foreach (var bankId in dellList)
                            await db.Money
                                .Where(m => m.Id == bankId)
                                .DeleteAsync();
                    }
                }
                catch (Exception e)
                {
                    Debugs.Repository.Exception(e);
                }
                
                Thread.Sleep(1000 * 30);
            }
        }

        //Dell
        private static List<int> DellList = new List<int>();

        public static void OnDell(int id)
        {
            lock (DellList)
                DellList.Add(id);
        }

    }
}