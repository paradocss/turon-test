using NeptuneEvo.Core;

namespace NeptuneEvo.Players.Models
{
    /// <summary>
    /// Черновик автономера (точка «Регистрация автономеров» за $ и донат-раздел «Номера» за UZC).
    /// Номер резервируется только при сохранении в инвентарь; незавершённый черновик живёт в SessionData.
    /// </summary>
    public class PlateDraft
    {
        public PlateKind Kind { get; set; } = PlateKind.Private;
        public string Region { get; set; } = "01";
        /// <summary>Физлицо: 3 буквы (L + LL); юрлицо: купленное буквосочетание</summary>
        public string Letters { get; set; } = "";
        public string Digits { get; set; } = "";
        /// <summary>Сколько раз крутили (для статистики/логов)</summary>
        public int Spins { get; set; } = 0;
        /// <summary>Юрлицо: сколько UZC уже заплачено за буквы (не возвращается при закрытии)</summary>
        public int Paid { get; set; } = 0;

        public string Number => Plates.Build(Kind, Region, Letters, Digits);
    }
}
