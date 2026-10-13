using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Database;
using GTANetworkAPI;
using LinqToDB;
using LinqToDB.Data;
using LinqToDB.Mapping;
using NeptuneEvo.Character;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Core
{
    /// <summary>Сообщение диалога репорта (таблица report_messages, создаётся при старте сервера)</summary>
    [Table("report_messages")]
    public class ReportMessage
    {
        [PrimaryKey, Identity, Column("id")] public int Id { get; set; }
        [Column("report_id")] public int ReportId { get; set; }
        /// <summary>0 — игрок, 1 — администратор, 2 — системное</summary>
        [Column("kind")] public sbyte Kind { get; set; }
        [Column("author")] public string Author { get; set; }
        [Column("text")] public string Text { get; set; }
        [Column("created")] public DateTime Created { get; set; }
    }

    /// <summary>
    /// Репорт как диалог (в духе Telegram): игрок и админ переписываются, пока диалог открыт.
    /// Закрывает игрок (server.reports.close) или администратор (админ-панель report.close) — в ленте системная строка.
    /// Заголовок диалога — таблица questions (Status 0 открыт / 1 закрыт, Respondent — последний ответивший админ),
    /// сообщения — report_messages. У старых репортов без сообщений лента собирается из Question/Response.
    /// Клиент игрока: client.reports.my / client.reports.thread / client.reports.msg; админ: client.adminpanel.data reportThread / reportMsg.
    /// </summary>
    public static class ReportDialogs
    {
        private static readonly nLog Log = new nLog("Core.ReportDialogs");
        public const int MaxText = 300;
        private const double PlayerCooldownSec = 3;

        /// <summary>Ленты открытых диалогов в памяти: id репорта → сообщения</summary>
        private static readonly Dictionary<int, List<ReportMessage>> Threads = new Dictionary<int, List<ReportMessage>>();
        private static readonly Dictionary<string, DateTime> LastSay = new Dictionary<string, DateTime>();

        public static object Dto(ReportMessage m) => new { k = m.Kind, a = m.Author ?? "", t = m.Text ?? "", at = m.Created.ToString("s") };

        /// <summary>Создать таблицу (идемпотентно) и поднять ленты открытых репортов</summary>
        public static void Init(IEnumerable<int> openIds)
        {
            var ids = openIds.ToList();
            Trigger.SetTask(async () =>
            {
                try
                {
                    await using var db = new ServerBD("MainDB");
                    await db.ExecuteAsync(@"CREATE TABLE IF NOT EXISTS `report_messages` (
                        `id` INT NOT NULL AUTO_INCREMENT,
                        `report_id` INT NOT NULL,
                        `kind` TINYINT NOT NULL DEFAULT 0,
                        `author` VARCHAR(64) NOT NULL DEFAULT '',
                        `text` VARCHAR(512) NOT NULL DEFAULT '',
                        `created` DATETIME NOT NULL,
                        PRIMARY KEY (`id`),
                        KEY `report_id` (`report_id`)
                    ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;");
                    if (ids.Count == 0) return;
                    var rows = await db.GetTable<ReportMessage>().Where(m => ids.Contains(m.ReportId)).OrderBy(m => m.Id).ToListAsync();
                    var heads = await db.Questions.Where(q => ids.Contains((int) q.ID)).ToListAsync();
                    Trigger.SetMainTask(() =>
                    {
                        foreach (var id in ids)
                        {
                            var list = rows.Where(r => r.ReportId == id).ToList();
                            if (list.Count == 0)
                            {
                                var q = heads.FirstOrDefault(h => (int) h.ID == id);
                                if (q != null) list = Legacy(q);
                            }
                            Threads[id] = list;
                        }
                    });
                }
                catch (Exception e)
                {
                    Log.Write($"Init Exception: {e}");
                }
            });
        }

        /// <summary>Лента старого репорта (до диалогов): вопрос + ответ</summary>
        private static List<ReportMessage> Legacy(Questions q)
        {
            var list = new List<ReportMessage>
            {
                new ReportMessage { ReportId = (int) q.ID, Kind = 0, Author = q.Author, Text = q.Question, Created = q.Opened }
            };
            if (!string.IsNullOrEmpty(q.Response))
                list.Add(new ReportMessage { ReportId = (int) q.ID, Kind = 1, Author = q.Respondent ?? "", Text = q.Response,
                    Created = q.Closed.HasValue && q.Closed.Value.Year > 2000 ? q.Closed.Value : q.Opened });
            return list;
        }

        public static List<ReportMessage> Thread(int id) => Threads.TryGetValue(id, out var l) ? l : null;

        /// <summary>Добавить сообщение: в память, в БД, и разослать автору репорта и админам</summary>
        public static void Add(int reportId, sbyte kind, string author, string text)
        {
            var report = ReportSys.Reports.TryGetValue(reportId, out var r) ? r : null;
            var msg = new ReportMessage { ReportId = reportId, Kind = kind, Author = author ?? "", Text = text ?? "", Created = DateTime.Now };
            if (!Threads.TryGetValue(reportId, out var list)) Threads[reportId] = list = new List<ReportMessage>();
            list.Add(msg);

            Trigger.SetTask(async () =>
            {
                try
                {
                    await using var db = new ServerBD("MainDB");
                    await db.InsertAsync(msg);
                }
                catch (Exception e)
                {
                    Log.Write($"Add Insert Exception: {e}");
                }
            });

            var json = JsonConvert.SerializeObject(new { rid = reportId, msg = Dto(msg) });
            var authorName = report?.Author;
            if (authorName != null)
            {
                var player = (ExtPlayer) NAPI.Player.GetPlayerFromName(authorName);
                if (player.IsCharacterData())
                    Trigger.ClientEvent(player, "client.reports.msg", json);
            }
            foreach (var admin in Main.AllAdminsOnline)
            {
                var cd = admin.GetCharacterData();
                if (cd == null || cd.AdminLVL < Main.ServerSettings.MinAdminLvlReport) continue;
                Trigger.ClientEvent(admin, "client.adminpanel.data", "reportMsg", json);
            }
        }

        /// <summary>Игрок пишет в свой открытый диалог (или /report при открытом диалоге)</summary>
        public static void PlayerSay(ExtPlayer player, string text)
        {
            var characterData = player.GetCharacterData();
            if (characterData == null) return;
            if (characterData.Unmute >= 1)
            {
                Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас мут — писать в репорт нельзя", 3000);
                return;
            }
            text = Main.BlockSymbols(Commands.RainbowExploit(text ?? "")).Trim();
            if (text.Length < 1) return;
            if (text.Length > MaxText) text = text.Substring(0, MaxText);
            var report = ReportSys.Reports.Values.FirstOrDefault(p => p.Author == player.Name && !p.Status);
            if (report == null)
            {
                Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Открытого диалога нет — создайте новый репорт", 3000);
                return;
            }
            if (LastSay.TryGetValue(player.Name, out var last) && (DateTime.Now - last).TotalSeconds < PlayerCooldownSec)
            {
                Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не так быстро — подождите пару секунд", 2000);
                return;
            }
            LastSay[player.Name] = DateTime.Now;
            Add(report.ID, 0, player.Name, text);

            // Уведомить админа, который ведёт диалог (или всех, если ещё не взят)
            foreach (var admin in Main.AllAdminsOnline)
            {
                var cd = admin.GetCharacterData();
                if (cd == null || cd.AdminLVL < Main.ServerSettings.MinAdminLvlReport) continue;
                if (report.BlockedBy.Length > 1 && report.BlockedBy != admin.Name) continue;
                Notify.Send(admin, NotifyType.Info, NotifyPosition.BottomCenter, $"Репорт #{report.ID}: новое сообщение от {player.Name}", 3000);
            }
        }

        /// <summary>Закрыть диалог: игроком (admin = null) или администратором</summary>
        public static void Close(int reportId, ExtPlayer by, bool isAdmin)
        {
            if (!ReportSys.Reports.TryGetValue(reportId, out var report) || report.Status) return;
            var now = DateTime.Now;
            Add(reportId, 2, isAdmin ? by.Name : "", isAdmin ? $"Диалог закрыт администратором {by.Name}" : "Диалог закрыт игроком");
            report.Status = true;
            report.ClosedDate = now;

            var respondent = isAdmin ? by.Name : null;
            Trigger.SetTask(async () =>
            {
                try
                {
                    await using var db = new ServerBD("MainDB");
                    var q = db.Questions.Where(v => v.ID == (uint) reportId).Set(v => v.Status, (sbyte) 1).Set(v => v.Closed, now);
                    if (respondent != null) q = q.Set(v => v.Respondent, respondent);
                    await q.UpdateAsync();
                }
                catch (Exception e)
                {
                    Log.Write($"Close Update Exception: {e}");
                }
            });

            var author = (ExtPlayer) NAPI.Player.GetPlayerFromName(report.Author);
            if (author.IsCharacterData())
            {
                if (isAdmin) Notify.Send(author, NotifyType.Info, NotifyPosition.BottomCenter, $"Администратор {by.Name} закрыл ваш репорт #{reportId}", 5000);
                Trigger.ClientEvent(author, "client.reports.closed", reportId);
            }
            Threads.Remove(reportId);
            ReportSys.RemovePublic(reportId);
        }

        /// <summary>Лента диалога: из памяти (открытый) или из БД (история)</summary>
        public static void LoadThread(int reportId, Action<List<ReportMessage>, Questions> done)
        {
            var mem = Thread(reportId)?.ToList(); // копия на основном потоке
            Trigger.SetTask(async () =>
            {
                try
                {
                    await using var db = new ServerBD("MainDB");
                    var head = await db.Questions.Where(q => q.ID == (uint) reportId).FirstOrDefaultAsync();
                    List<ReportMessage> list = mem;
                    if (list == null)
                    {
                        list = await db.GetTable<ReportMessage>().Where(m => m.ReportId == reportId).OrderBy(m => m.Id).ToListAsync();
                        if (list.Count == 0 && head != null) list = Legacy(head);
                    }
                    Trigger.SetMainTask(() => done(list, head));
                }
                catch (Exception e)
                {
                    Log.Write($"LoadThread Exception: {e}");
                }
            });
        }
    }
}
