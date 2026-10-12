using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using GTANetworkAPI;
using LinqToDB;
using LinqToDB.Data;
using Redage.SDK;

namespace NeptuneEvo.Persistence
{
    /// <summary>
    /// Write-behind сервис почти мгновенного сохранения критичных данных.
    ///
    /// Любое изменение денег (наличные / банк), RedBucks, предметов, владельцев домов/бизнесов/гаражей
    /// и владельца авто помечается "грязным". Фоновый поток раз в FlushIntervalMs (или сразу по RequestFlush)
    /// забирает весь набор изменений и пишет его в БД ОДНОЙ транзакцией узкими UPDATE-ами.
    ///
    /// Атомарность передач: изменения обеих сторон, сделанные внутри using (PersistenceService.Atomic()),
    /// гарантированно попадают в один и тот же flush (одну транзакцию) - либо записались обе стороны, либо ни одна.
    /// </summary>
    public static class PersistenceService
    {
        private static readonly nLog Log = new nLog("Persistence");

        public const int FlushIntervalMs = 3000;
        /// <summary>Сколько домов/гаражей/бизнесов максимум сохранять за один flush (SavingHouses помечает все дома раз в 5 минут).</summary>
        private const int MaxPropertyPerFlush = 400;

        private class ItemUpdateData
        {
            public string DataId;
            public int Count;
            public string Data;
            public string Location;
            public int SlotId;
        }

        private class BankSnapshot
        {
            public int Id;
            public long Balance;
            public string Holder;
        }

        private class FlushBatch
        {
            public List<KeyValuePair<int, long>> Money = new List<KeyValuePair<int, long>>();
            public List<KeyValuePair<string, int>> RedBucks = new List<KeyValuePair<string, int>>();
            public List<KeyValuePair<int, ItemUpdateData>> ItemUpdates = new List<KeyValuePair<int, ItemUpdateData>>();
            public List<int> ItemDeletes = new List<int>();
            public List<string> VehicleHolders = new List<string>();
            public List<Houses.House> Houses = new List<Houses.House>();
            public List<Houses.Garage> Garages = new List<Houses.Garage>();
            public List<Core.Business> Businesses = new List<Core.Business>();
            public List<BankSnapshot> Banks = new List<BankSnapshot>();

            public bool IsEmpty =>
                Money.Count == 0 && RedBucks.Count == 0 && ItemUpdates.Count == 0 && ItemDeletes.Count == 0 &&
                VehicleHolders.Count == 0 && Houses.Count == 0 && Garages.Count == 0 && Businesses.Count == 0 &&
                Banks.Count == 0;
        }

        // Грязные наборы. Значение - последнее известное состояние (коалесинг: много изменений -> одна запись).
        private static readonly ConcurrentDictionary<int, long> DirtyMoney = new ConcurrentDictionary<int, long>();
        private static readonly ConcurrentDictionary<string, int> DirtyRedBucks = new ConcurrentDictionary<string, int>();
        private static readonly ConcurrentDictionary<int, ItemUpdateData> DirtyItemUpdates = new ConcurrentDictionary<int, ItemUpdateData>();
        private static readonly ConcurrentDictionary<int, byte> DirtyItemDeletes = new ConcurrentDictionary<int, byte>();
        private static readonly ConcurrentDictionary<string, byte> DirtyVehicleHolders = new ConcurrentDictionary<string, byte>();

        // Atomic(): main-поток берёт read-lock на время передачи, flush берёт write-lock только на время "снимка" (микросекунды).
        private static readonly ReaderWriterLockSlim BatchLock = new ReaderWriterLockSlim(LockRecursionPolicy.SupportsRecursion);
        // Flush-и строго последовательны - более новое значение никогда не перезапишется более старым.
        private static readonly SemaphoreSlim FlushLock = new SemaphoreSlim(1, 1);
        private static readonly AutoResetEvent WakeEvent = new AutoResetEvent(false);
        private static int _started;

        #region Lifecycle

        public static void Start()
        {
            if (Interlocked.Exchange(ref _started, 1) == 1)
                return;

            var thread = new Thread(Worker)
            {
                IsBackground = true,
                Name = "PersistenceFlush"
            };
            thread.Start();
            Log.Write($"Persistence service started (interval {FlushIntervalMs} ms)", nLog.Type.Success);
        }

        private static void Worker()
        {
            while (true)
            {
                try
                {
                    WakeEvent.WaitOne(FlushIntervalMs);
                    // небольшой дебаунс - собираем пачку изменений, пришедших почти одновременно
                    Thread.Sleep(50);
                    FlushAsync().GetAwaiter().GetResult();
                }
                catch (Exception e)
                {
                    Log.Write($"Worker Exception: {e}");
                    Thread.Sleep(1000);
                }
            }
        }

        #endregion

        #region Marking

        /// <summary>Наличные персонажа изменились (значение - новое значение).</summary>
        public static void MarkMoney(int uuid, long money)
        {
            if (uuid <= 0) return;
            DirtyMoney[uuid] = money;
        }

        public static void MarkRedBucks(string login, int redBucks)
        {
            if (string.IsNullOrEmpty(login)) return;
            DirtyRedBucks[login] = redBucks;
        }

        public static void MarkItemUpdate(int sqlId, string dataId, int count, string data, string location, int slotId)
        {
            if (sqlId <= 0) return;
            DirtyItemUpdates[sqlId] = new ItemUpdateData
            {
                DataId = dataId,
                Count = count,
                Data = data,
                Location = location,
                SlotId = slotId
            };
        }

        public static bool IsItemUpdatePending(int sqlId) => DirtyItemUpdates.ContainsKey(sqlId);

        public static void MarkItemDelete(int sqlId)
        {
            if (sqlId <= 0) return;
            DirtyItemUpdates.TryRemove(sqlId, out _);
            DirtyItemDeletes[sqlId] = 0;
        }

        public static void MarkVehicleHolder(string number)
        {
            if (string.IsNullOrEmpty(number)) return;
            DirtyVehicleHolders[number] = 0;
        }

        /// <summary>Разбудить поток сохранения немедленно (не ждать 3 секунды).</summary>
        public static void RequestFlush() => WakeEvent.Set();

        /// <summary>
        /// Область атомарной операции (передача между игроками): всё, что помечено внутри, попадёт в один flush/транзакцию.
        /// Использовать только синхронно (без await внутри), на одном потоке.
        /// </summary>
        public static IDisposable Atomic() => new AtomicScope();

        private sealed class AtomicScope : IDisposable
        {
            private bool _disposed;

            public AtomicScope()
            {
                BatchLock.EnterReadLock();
            }

            public void Dispose()
            {
                if (_disposed) return;
                _disposed = true;
                BatchLock.ExitReadLock();
                RequestFlush();
            }
        }

        /// <summary>
        /// Сохранить всё накопленное прямо сейчас (вне main-потока), затем выполнить onCommitted в main-потоке.
        /// Используется для передач: уведомление "успешно" отправляется только после записи в БД.
        /// </summary>
        public static void CommitThen(Action onCommitted)
        {
            Task.Run(async () =>
            {
                try
                {
                    await FlushAsync();
                }
                catch (Exception e)
                {
                    Log.Write($"CommitThen flush Exception: {e}");
                }

                if (onCommitted == null) return;

                NAPI.Task.Run(() =>
                {
                    try
                    {
                        onCommitted();
                    }
                    catch (Exception e)
                    {
                        Log.Write($"CommitThen callback Exception: {e}");
                    }
                });
            });
        }

        #endregion

        #region Flush

        /// <summary>Сбросить в БД всё, что накопилось на данный момент. Безопасно вызывать из любого не-main потока.</summary>
        public static async Task FlushAsync()
        {
            // Нельзя брать write-lock из потока, который сам держит Atomic() - просто попросим фоновый поток.
            if (BatchLock.IsReadLockHeld)
            {
                RequestFlush();
                return;
            }

            await FlushLock.WaitAsync();
            try
            {
                var batch = TakeSnapshot();
                if (batch.IsEmpty)
                    return;

                try
                {
                    await WriteBatch(batch);
                }
                catch (Exception e)
                {
                    Log.Write($"Flush Exception (batch will be retried): {e}");
                    Requeue(batch);
                }
            }
            finally
            {
                FlushLock.Release();
            }
        }

        /// <summary>Сбросить всё до пустых очередей (например, при остановке сервера).</summary>
        public static async Task FlushAllAsync(int maxRounds = 50)
        {
            for (var i = 0; i < maxRounds; i++)
            {
                await FlushAsync();
                if (!HasPending())
                    return;
            }
        }

        private static bool HasPending()
        {
            return !DirtyMoney.IsEmpty || !DirtyRedBucks.IsEmpty || !DirtyItemUpdates.IsEmpty ||
                   !DirtyItemDeletes.IsEmpty || !DirtyVehicleHolders.IsEmpty ||
                   MoneySystem.Bank.Accounts.Values.Any(b => b.IsSave) ||
                   NeptuneEvo.Houses.HouseManager.Houses.ToList().Any(h => h != null && h.IsSave) ||
                   NeptuneEvo.Houses.GarageManager.Garages.Values.ToList().Any(g => g != null && g.IsSave) ||
                   Core.BusinessManager.BizList.Values.Any(b => b.IsSave);
        }

        private static List<KeyValuePair<TKey, TValue>> Drain<TKey, TValue>(ConcurrentDictionary<TKey, TValue> dict)
        {
            var result = new List<KeyValuePair<TKey, TValue>>();
            foreach (var key in dict.Keys)
            {
                if (dict.TryRemove(key, out var value))
                    result.Add(new KeyValuePair<TKey, TValue>(key, value));
            }
            return result;
        }

        private static FlushBatch TakeSnapshot()
        {
            var batch = new FlushBatch();

            // Недвижимость собираем ДО банков: House.Save/Business.Save помечают свой банковский счёт.
            List<Houses.House> houses;
            List<Houses.Garage> garages;
            List<Core.Business> businesses;
            try
            {
                houses = NeptuneEvo.Houses.HouseManager.Houses.ToList()
                    .Where(h => h != null && h.IsSave)
                    .Take(MaxPropertyPerFlush)
                    .ToList();
            }
            catch (InvalidOperationException)
            {
                houses = new List<Houses.House>(); // коллекция изменилась во время копирования - возьмём в следующий раз
            }
            try
            {
                garages = NeptuneEvo.Houses.GarageManager.Garages.Values.ToList()
                    .Where(g => g != null && g.IsSave)
                    .Take(MaxPropertyPerFlush)
                    .ToList();
            }
            catch (InvalidOperationException)
            {
                garages = new List<Houses.Garage>();
            }
            businesses = Core.BusinessManager.BizList.Values
                .Where(b => b.IsSave)
                .Take(MaxPropertyPerFlush)
                .ToList();

            BatchLock.EnterWriteLock();
            try
            {
                batch.Money = Drain(DirtyMoney);
                batch.RedBucks = Drain(DirtyRedBucks);
                batch.ItemUpdates = Drain(DirtyItemUpdates);
                batch.ItemDeletes = Drain(DirtyItemDeletes).Select(kv => kv.Key).ToList();
                batch.VehicleHolders = Drain(DirtyVehicleHolders).Select(kv => kv.Key).ToList();

                foreach (var house in houses)
                {
                    house.IsSave = false;
                    MoneySystem.Bank.SetSave(house.BankID);
                    batch.Houses.Add(house);
                }
                foreach (var garage in garages)
                {
                    garage.IsSave = false;
                    batch.Garages.Add(garage);
                }
                foreach (var biz in businesses)
                {
                    biz.IsSave = false;
                    MoneySystem.Bank.SetSave(biz.BankID);
                    batch.Businesses.Add(biz);
                }

                foreach (var bank in MoneySystem.Bank.Accounts.Values)
                {
                    if (!bank.IsSave) continue;
                    bank.IsSave = false;
                    string holder = null;
                    if (bank.IsSaveHolder)
                    {
                        bank.IsSaveHolder = false;
                        holder = bank.Holder;
                    }
                    batch.Banks.Add(new BankSnapshot { Id = bank.ID, Balance = bank.Balance, Holder = holder });
                }
            }
            finally
            {
                BatchLock.ExitWriteLock();
            }

            return batch;
        }

        private static async Task WriteBatch(FlushBatch batch)
        {
            await using var db = new ServerBD("MainDB"); // В отдельном потоке

            await db.BeginTransactionAsync();
            try
            {
                foreach (var kv in batch.Money)
                {
                    var uuid = kv.Key;
                    var money = Convert.ToInt32(Math.Min(Math.Max(kv.Value, int.MinValue), int.MaxValue));
                    await db.Characters
                        .Where(v => v.Uuid == uuid)
                        .Set(v => v.Money, money)
                        .UpdateAsync();
                }

                foreach (var kv in batch.RedBucks)
                {
                    var login = kv.Key;
                    var redBucks = kv.Value;
                    await db.Accounts
                        .Where(v => v.Login == login)
                        .Set(v => v.Redbucks, redBucks)
                        .UpdateAsync();
                }

                foreach (var bank in batch.Banks)
                {
                    var id = bank.Id;
                    var balance = Convert.ToInt32(Math.Min(Math.Max(bank.Balance, int.MinValue), int.MaxValue));
                    var update = db.Money
                        .Where(m => m.Id == id)
                        .Set(m => m.Balance, balance);
                    if (bank.Holder != null)
                    {
                        var holder = bank.Holder;
                        update = update.Set(m => m.Holder, holder);
                    }
                    await update.UpdateAsync();
                }

                foreach (var kv in batch.ItemUpdates)
                {
                    var sqlId = kv.Key;
                    var item = kv.Value;
                    await db.ItemsData
                        .Where(v => v.AutoId == sqlId)
                        .Set(v => v.DataId, item.DataId)
                        .Set(v => v.ItemCount, item.Count)
                        .Set(v => v.ItemData, item.Data)
                        .Set(v => v.Location, item.Location)
                        .Set(v => v.SlotId, Convert.ToInt16(item.SlotId))
                        .UpdateAsync();
                }

                foreach (var sqlId in batch.ItemDeletes)
                {
                    var id = sqlId;
                    await db.ItemsData
                        .Where(v => v.AutoId == id)
                        .DeleteAsync();

                    await db.Notes
                        .Where(v => v.ItemId == id)
                        .DeleteAsync();
                }

                foreach (var number in batch.VehicleHolders)
                {
                    var vehicleData = Core.VehicleManager.GetVehicleToNumber(number);
                    if (vehicleData == null) continue;
                    var sqlId = vehicleData.SqlId;
                    var holder = vehicleData.Holder;
                    await db.Vehicles
                        .Where(v => v.AutoId == sqlId)
                        .Set(v => v.Holder, holder)
                        .UpdateAsync();
                }

                // Save() этих сущностей сами ловят исключения и сбрасывают IsSave - вызываем как есть.
                foreach (var house in batch.Houses)
                    await house.Save(db);

                foreach (var garage in batch.Garages)
                    await garage.Save(db);

                foreach (var biz in batch.Businesses)
                    await biz.Save(db);

                await db.CommitTransactionAsync();
            }
            catch
            {
                try
                {
                    await db.RollbackTransactionAsync();
                }
                catch (Exception e)
                {
                    Log.Write($"Rollback Exception: {e}");
                }
                throw;
            }
        }

        /// <summary>Вернуть неудавшийся пакет в очередь, не затирая более свежие значения.</summary>
        private static void Requeue(FlushBatch batch)
        {
            foreach (var kv in batch.Money)
                DirtyMoney.TryAdd(kv.Key, kv.Value);
            foreach (var kv in batch.RedBucks)
                DirtyRedBucks.TryAdd(kv.Key, kv.Value);
            foreach (var kv in batch.ItemUpdates)
            {
                if (!DirtyItemDeletes.ContainsKey(kv.Key))
                    DirtyItemUpdates.TryAdd(kv.Key, kv.Value);
            }
            foreach (var id in batch.ItemDeletes)
                DirtyItemDeletes.TryAdd(id, 0);
            foreach (var number in batch.VehicleHolders)
                DirtyVehicleHolders.TryAdd(number, 0);
            foreach (var house in batch.Houses)
                house.IsSave = true;
            foreach (var garage in batch.Garages)
                garage.IsSave = true;
            foreach (var biz in batch.Businesses)
                biz.IsSave = true;
            foreach (var bank in batch.Banks)
            {
                var data = MoneySystem.Bank.Get(bank.Id);
                if (data == null) continue;
                data.IsSave = true;
                if (bank.Holder != null)
                    data.IsSaveHolder = true;
            }
        }

        #endregion
    }
}
