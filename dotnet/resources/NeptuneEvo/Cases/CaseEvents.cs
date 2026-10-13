using System;
using GTANetworkAPI;
using NeptuneEvo.Handles;
using NeptuneEvo.Character;
using Redage.SDK;

namespace NeptuneEvo.Cases
{
    /// <summary>
    /// События интерфейса кейсов.
    /// Сервер -> клиент: client.cases.state / items / result / wins / feed / feedPush (JSON).
    /// </summary>
    public class CaseEvents : Script
    {
        private static readonly nLog Log = new nLog("Cases");

        [RemoteEvent("server.cases.state")]
        public void State(ExtPlayer player)
        {
            try
            {
                if (!player.IsCharacterData()) return;
                if (CaseService.Get(player) == null)
                {
                    // Состояние грузится из БД - ответим, когда загрузится
                    Timers.StartOnce(700, () => { if (player.IsCharacterData()) CaseService.SendState(player); }, true);
                    return;
                }
                CaseService.SendState(player);
            }
            catch (Exception e) { Log.Write($"State Exception: {e}"); }
        }

        [RemoteEvent("server.cases.items")]
        public void Items(ExtPlayer player, int caseId)
        {
            try
            {
                if (!player.IsCharacterData()) return;
                CaseService.SendItems(player, caseId);
            }
            catch (Exception e) { Log.Write($"Items Exception: {e}"); }
        }

        [RemoteEvent("server.cases.buy")]
        public void Buy(ExtPlayer player, int caseId, int count)
        {
            try { CaseService.Buy(player, caseId, count); }
            catch (Exception e) { Log.Write($"Buy Exception: {e}"); }
        }

        [RemoteEvent("server.cases.open")]
        public void Open(ExtPlayer player, int caseId, int count)
        {
            try { CaseService.Open(player, caseId, count); }
            catch (Exception e) { Log.Write($"Open Exception: {e}"); }
        }

        [RemoteEvent("server.cases.wins")]
        public void Wins(ExtPlayer player)
        {
            try
            {
                if (!player.IsCharacterData()) return;
                CaseService.SendWins(player);
            }
            catch (Exception e) { Log.Write($"Wins Exception: {e}"); }
        }

        /// <summary>winId - id выигрыша или "all"</summary>
        [RemoteEvent("server.cases.take")]
        public void Take(ExtPlayer player, string winId)
        {
            try { CaseService.Take(player, winId ?? ""); }
            catch (Exception e) { Log.Write($"Take Exception: {e}"); }
        }

        /// <summary>winId - id выигрыша или "all" (дорогие не продаются); confirmed - второе подтверждение для дорогого приза</summary>
        [RemoteEvent("server.cases.sell")]
        public void Sell(ExtPlayer player, string winId, bool confirmed)
        {
            try { CaseService.Sell(player, winId ?? "", confirmed); }
            catch (Exception e) { Log.Write($"Sell Exception: {e}"); }
        }

        [RemoteEvent("server.cases.feed")]
        public void Feed(ExtPlayer player)
        {
            try
            {
                if (!player.IsCharacterData()) return;
                CaseService.SendFeed(player);
            }
            catch (Exception e) { Log.Write($"Feed Exception: {e}"); }
        }
    }
}
