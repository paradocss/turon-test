using System;
using LinqToDB;
using LinqToDB.Mapping;

namespace Database
{
    // Таблицы системы кейсов (миграция: database/migrations/2026-10-cases.sql)
    public partial class ServerBD
    {
        public ITable<CaseOwned> CaseOwned => this.GetTable<CaseOwned>();
        public ITable<CaseWins>  CaseWins  => this.GetTable<CaseWins>();
        public ITable<CaseState> CaseState => this.GetTable<CaseState>();
    }

    /// <summary>Купленные, но ещё не открытые кейсы</summary>
    [Table("case_owned")]
    public class CaseOwned
    {
        [Column("login"),  PrimaryKey(0), NotNull] public string Login  { get; set; }
        [Column("caseid"), PrimaryKey(1), NotNull] public int    CaseId { get; set; }
        [Column("count"),                 NotNull] public int    Count  { get; set; }
    }

    /// <summary>Выигрыши, которые игрок ещё не забрал и не продал</summary>
    [Table("case_wins")]
    public class CaseWins
    {
        [Column("id"),        PrimaryKey, NotNull] public string   Id        { get; set; }
        [Column("login"),                 NotNull] public string   Login     { get; set; }
        [Column("caseid"),                NotNull] public int      CaseId    { get; set; }
        [Column("itemindex"),             NotNull] public int      ItemIndex { get; set; }
        [Column("name"),                  NotNull] public string   Name      { get; set; }
        [Column("amount"),                NotNull] public int      Amount    { get; set; }
        [Column("price"),                 NotNull] public int      Price     { get; set; }
        [Column("created"),               NotNull] public DateTime Created   { get; set; }
    }

    /// <summary>Счётчик игрового времени для бесплатного кейса и счётчики гаранта</summary>
    [Table("case_state")]
    public class CaseState
    {
        [Column("login"),    PrimaryKey, NotNull] public string Login    { get; set; }
        [Column("playtime"),             NotNull] public int    Playtime { get; set; }
        [Column("pity"),                 NotNull] public string Pity     { get; set; }
    }
}
