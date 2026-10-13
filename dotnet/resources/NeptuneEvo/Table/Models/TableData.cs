using System;
using System.Collections.Generic;
using System.Linq;
using Database;
using LinqToDB;
using NeptuneEvo.Chars;
using NeptuneEvo.Handles;
using NeptuneEvo.Table.Tasks.Models;
using Newtonsoft.Json;

namespace NeptuneEvo.Table.Models
{
    public class TableData
    {
        public string Name { get; set; } 
        public int Id { get; set; }
        public bool IsOpenStock { get; set; } = false;
        /// <summary>
        /// Склад (деньги/наркотики/материалы/аптечки) изменился - сохранится write-behind сервисом (Persistence) в течение ~3 сек.
        /// Ставится автоматически любым изменением значений ниже.
        /// </summary>
        [JsonIgnore]
        public bool IsSaveStock = false;
        private int _drugs = 0;
        private int _materials = 0;
        private int _medKits = 0;
        private int _money = 0;
        public int Drugs
        {
            get => _drugs;
            set { if (_drugs == value) return; _drugs = value; IsSaveStock = true; }
        }
        public int Materials
        {
            get => _materials;
            set { if (_materials == value) return; _materials = value; IsSaveStock = true; }
        }
        public int MedKits
        {
            get => _medKits;
            set { if (_medKits == value) return; _medKits = value; IsSaveStock = true; }
        }
        public int Money
        {
            get => _money;
            set { if (_money == value) return; _money = value; IsSaveStock = true; }
        }
        public string Discord;

        public List<BoardData> BoardsList = new List<BoardData>();
        public Dictionary<int, DepartmentData> Departments = new Dictionary<int, DepartmentData>();
        public List<RankToAccess> DefaultAccess { get; set; } = new List<RankToAccess>();
        public Dictionary<int, RankData> Ranks { get; set; } = new Dictionary<int, RankData>();
        public List<WeaponSetData> WeaponSetsData { get; set; } = new List<WeaponSetData>();
        public TableTaskPlayerData[] TasksData = null;
        public ExtTextLabel StockLabel { get; set; } = null;

        public int LeaderRank() => this.Ranks.Keys.OrderBy(r => r).LastOrDefault();
    }
}