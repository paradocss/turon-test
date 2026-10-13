using System;

namespace NeptuneEvo.Chars.Models
{
    /// <summary>
    /// Серверное состояние партии в «Сапёр» (донат мини-игра).
    /// Поле: Rows рядов по Columns клеток, в каждом ряду ровно одна мина.
    /// Позиции мин генерируются на сервере и не отправляются клиенту до конца партии
    /// (кроме мины уже пройденного ряда).
    /// </summary>
    public class SapperGameData
    {
        public const int Rows = 7;
        public const int Columns = 5;

        public readonly object Lock = new object();
        /// <summary>Ставка (UZC), уже списана</summary>
        public int Bet;
        /// <summary>Индекс мины (столбец) для каждого ряда</summary>
        public int[] Mines = new int[Rows];
        /// <summary>Количество пройденных рядов (= текущий ряд)</summary>
        public int Opened = 0;
        /// <summary>Партия завершена (выигрыш/проигрыш/возврат)</summary>
        public bool Finished = false;
        public DateTime StartTime = DateTime.Now;
        public DateTime LastAction = DateTime.MinValue;
    }
}
