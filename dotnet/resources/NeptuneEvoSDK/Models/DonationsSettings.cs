using System.Collections.Generic;
namespace Redage.SDK.Models
{
    public class DonationsSettings : Mysql
    {
        /// <summary>
        /// Включена ли проверка доната
        /// </summary>
        public bool IsCheck = false;
        /// <summary>
        /// Бонус при пополнении
        /// </summary>
        public bool IsSaleEnable = false;
        /// <summary>
        /// Курс обмена: 1 UZC = 10 × Convert $ (35 → 350 $)
        /// </summary>
        public short Convert = 35;
        /// <summary>
        /// Множетель доната
        /// </summary>
        public short Multiplier = 2;
        // Деньги с донат 
        /// <summary>
        /// UZC в счастливых часах (было 50 RB)
        /// </summary>
        public int HappyHoursRB = 7;
    }
    
}