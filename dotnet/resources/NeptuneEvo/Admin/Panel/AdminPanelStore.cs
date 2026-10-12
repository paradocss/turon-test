using System;
using System.Collections.Generic;
using System.Linq;
using Redage.SDK;

namespace NeptuneEvo.AdminPanel
{
    /// <summary>
    /// Сохранённая админом точка телепорта.
    /// </summary>
    public class AdminPanelPoint
    {
        public string Name { get; set; } = "";
        public float X { get; set; }
        public float Y { get; set; }
        public float Z { get; set; }
        public uint Dimension { get; set; } = 0;
    }

    /// <summary>
    /// Запись журнала действий, выполненных через админ-панель (в памяти, последние N).
    /// </summary>
    public class AdminPanelLogEntry
    {
        public DateTime Time { get; set; }
        public string Admin { get; set; }
        public string Action { get; set; }
        public string Target { get; set; }
    }

    /// <summary>
    /// Хранилище точек телепорта (settings/adminPanelPoints.json, ключ — UUID персонажа) и журнала панели.
    /// </summary>
    public static class AdminPanelStore
    {
        private static readonly nLog Log = new nLog("AdminPanel.Store");

        private const string PointsFile = "adminPanelPoints";
        public const int MaxPointsPerAdmin = 30;
        public const int MaxLogEntries = 300;

        private static readonly object PointsLock = new object();
        private static Dictionary<int, List<AdminPanelPoint>> points = null;

        private static readonly object LogLock = new object();
        private static readonly LinkedList<AdminPanelLogEntry> panelLog = new LinkedList<AdminPanelLogEntry>();

        private static Dictionary<int, List<AdminPanelPoint>> Points
        {
            get
            {
                if (points == null)
                {
                    try
                    {
                        points = Settings.ReadAsync(PointsFile, new Dictionary<int, List<AdminPanelPoint>>())
                                 ?? new Dictionary<int, List<AdminPanelPoint>>();
                    }
                    catch (Exception e)
                    {
                        Log.Write($"Load points Exception: {e}");
                        points = new Dictionary<int, List<AdminPanelPoint>>();
                    }
                }
                return points;
            }
        }

        public static List<AdminPanelPoint> GetPoints(int uuid)
        {
            lock (PointsLock)
            {
                return Points.TryGetValue(uuid, out var list) ? list.ToList() : new List<AdminPanelPoint>();
            }
        }

        public static bool AddPoint(int uuid, AdminPanelPoint point)
        {
            lock (PointsLock)
            {
                if (!Points.TryGetValue(uuid, out var list))
                {
                    list = new List<AdminPanelPoint>();
                    Points[uuid] = list;
                }
                if (list.Count >= MaxPointsPerAdmin) return false;
                list.Add(point);
                SavePoints();
                return true;
            }
        }

        public static bool RemovePoint(int uuid, int index)
        {
            lock (PointsLock)
            {
                if (!Points.TryGetValue(uuid, out var list)) return false;
                if (index < 0 || index >= list.Count) return false;
                list.RemoveAt(index);
                SavePoints();
                return true;
            }
        }

        private static void SavePoints()
        {
            try
            {
                Settings.Save(PointsFile, points);
            }
            catch (Exception e)
            {
                Log.Write($"SavePoints Exception: {e}");
            }
        }

        public static void AddLog(string admin, string action, string target)
        {
            lock (LogLock)
            {
                panelLog.AddFirst(new AdminPanelLogEntry
                {
                    Time = DateTime.Now,
                    Admin = admin,
                    Action = action,
                    Target = string.IsNullOrEmpty(target) ? "-" : target
                });
                while (panelLog.Count > MaxLogEntries) panelLog.RemoveLast();
            }
        }

        public static List<AdminPanelLogEntry> GetLog(int limit)
        {
            lock (LogLock)
            {
                return panelLog.Take(limit).ToList();
            }
        }
    }
}
